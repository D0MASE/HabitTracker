import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ArrowLeft, CalendarCheck, CalendarDays, Coins, Gift, Pencil, Plus, Trash2 } from 'lucide-react'
import { completionsApi, goalsApi, habitsApi } from '../api/endpoints'
import PageHeader from '../components/PageHeader'
import Pagination from '../components/Pagination'
import Skeleton from '../components/Skeleton'
import Spinner from '../components/Spinner'
import EmptyState from '../components/EmptyState'
import ConfirmDialog from '../components/ConfirmDialog'
import { CompletionFormModal } from '../components/forms'
import { useToast } from '../components/Toast'
import { NotFoundPage } from './ErrorPages'
import { formatDate, formatMoney, toDateInput } from '../utils/format'
import useQueryState from '../utils/useQueryState'

export default function HabitDetailPage() {
  const { goalId, habitId } = useParams()
  const toast = useToast()
  const [goal, setGoal] = useState(null)
  const [habit, setHabit] = useState(null)
  const [notFound, setNotFound] = useState(false)
  const [completions, setCompletions] = useState(null)
  // Date range and page are in the URL: ...?from=2026-11-01&to=2026-11-30&page=2
  const [query, setQuery] = useQueryState({ from: '', to: '', page: 1 })
  const { page } = query
  const range = useMemo(() => ({ from: query.from, to: query.to }), [query.from, query.to])
  const setPage = (value, replace = false) => setQuery({ page: value }, { replace })
  const [modal, setModal] = useState(null)

  useEffect(() => {
    // Hierarchical URL: the habit is found only inside this goal of this user.
    Promise.all([goalsApi.get(goalId), habitsApi.get(goalId, habitId)])
      .then(([goalData, habitData]) => {
        setGoal(goalData)
        setHabit(habitData)
      })
      .catch((err) => (err.status === 404 ? setNotFound(true) : toast.error(err.message)))
  }, [goalId, habitId, toast])

  const load = useCallback(async () => {
    try {
      setCompletions(await completionsApi.list(goalId, habitId, { ...range, page, pageSize: 10 }))
    } catch (err) {
      if (err.status !== 404) toast.error(err.message)
    }
  }, [goalId, habitId, range, page, toast])

  useEffect(() => {
    load()
  }, [load])

  if (notFound) return <NotFoundPage />
  if (!habit) return <Spinner />

  const changeRange = (event) => {
    setQuery({ [event.target.name]: event.target.value, page: 1 })
  }

  const create = async (form) => {
    try {
      await completionsApi.create(goalId, habitId, form)
    } catch (err) {
      if (err.status === 409) throw new Error('Ši diena jau pažymėta.')
      throw err
    }
    toast.success(`Pažymėta: ${formatDate(form.date)}.`)
    load()
  }

  const update = async (form) => {
    try {
      await completionsApi.update(goalId, habitId, modal.completion.id, form)
    } catch (err) {
      if (err.status === 409) throw new Error('Ši diena jau pažymėta kitame įraše.')
      throw err
    }
    toast.success('Atlikimas atnaujintas.')
    load()
  }

  const remove = async () => {
    await completionsApi.remove(goalId, habitId, modal.completion.id)
    toast.success('Atlikimas ištrintas.')
    load()
  }

  const completeToday = async () => {
    try {
      await completionsApi.create(goalId, habitId, { date: toDateInput(), note: null })
      toast.success(`Puiku! +${formatMoney(habit.dailyReward)}`)
      load()
    } catch (err) {
      if (err.status === 409) toast.info('Šiandien jau pažymėta.')
      else toast.error(err.message)
    }
  }

  return (
    <>
      <PageHeader
        icon={CalendarDays}
        title={habit.name}
        subtitle={habit.description}
        actions={
          <>
            <button type="button" className="btn btn--success" onClick={completeToday}>
              <CalendarCheck size={18} /> Atlikta šiandien
            </button>
            <button type="button" className="btn" onClick={() => setModal({ type: 'create' })}>
              <Plus size={18} /> Pažymėti kitą dieną
            </button>
          </>
        }
      >
        <Link to={`/goals/${goalId}`} className="back-link"><ArrowLeft size={18} /> {goal?.name}</Link>
      </PageHeader>

      <div className="item-card__meta" style={{ marginBottom: 20 }}>
        <span className="badge badge--accent"><Coins size={14} /> {formatMoney(habit.dailyReward)} už dieną</span>
        {habit.weeklyReward !== null && (
          <span className="badge badge--success"><Gift size={14} /> {formatMoney(habit.weeklyReward)} už pilną savaitę</span>
        )}
      </div>

      <div className="toolbar">
        <div className="field">
          <label htmlFor="from">Nuo</label>
          <input id="from" name="from" type="date" className="input" value={range.from} max={range.to || undefined}
            onChange={changeRange} />
        </div>
        <div className="field">
          <label htmlFor="to">Iki</label>
          <input id="to" name="to" type="date" className="input" value={range.to} min={range.from || undefined}
            onChange={changeRange} />
        </div>
        {(range.from || range.to) && (
          <button type="button" className="btn btn--ghost" onClick={() => setQuery({ from: '', to: '', page: 1 })}>
            Išvalyti
          </button>
        )}
      </div>

      {!completions ? (
        <Skeleton count={1} height={320} />
      ) : completions.items.length === 0 ? (
        <EmptyState title="Atlikimų nėra" text="Pažymėkite, kada atlikote šį įprotį." />
      ) : (
        <div className="table-wrap fade-in">
          <table className="table">
            <thead>
              <tr>
                <th>Data</th>
                <th>Pastaba</th>
                <th aria-label="Veiksmai" />
              </tr>
            </thead>
            <tbody>
              {completions.items.map((completion) => (
                <tr key={completion.id}>
                  <td><strong>{formatDate(completion.date)}</strong></td>
                  <td className="muted">{completion.note || '—'}</td>
                  <td style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>
                    <button type="button" className="icon-button" aria-label="Redaguoti"
                      onClick={() => setModal({ type: 'edit', completion })}>
                      <Pencil size={18} />
                    </button>
                    <button type="button" className="icon-button icon-button--danger" aria-label="Ištrinti"
                      onClick={() => setModal({ type: 'delete', completion })}>
                      <Trash2 size={18} />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {completions && (
        <Pagination page={page} totalPages={completions.totalPages} totalCount={completions.totalCount} onChange={setPage} />
      )}

      {modal?.type === 'create' && <CompletionFormModal onSave={create} onClose={() => setModal(null)} />}
      {modal?.type === 'edit' && (
        <CompletionFormModal completion={modal.completion} onSave={update} onClose={() => setModal(null)} />
      )}
      {modal?.type === 'delete' && (
        <ConfirmDialog title="Ištrinti atlikimą?" onConfirm={remove} onClose={() => setModal(null)}
          message={`Atlikimas ${formatDate(modal.completion.date)} bus ištrintas.`} />
      )}
    </>
  )
}
