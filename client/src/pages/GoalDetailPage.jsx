import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ArrowLeft, ArrowRight, CalendarCheck, Coins, Gift, ListChecks, Pencil, Plus, Search, Trash2 } from 'lucide-react'
import { completionsApi, goalsApi, habitsApi } from '../api/endpoints'
import PageHeader from '../components/PageHeader'
import Pagination from '../components/Pagination'
import Skeleton from '../components/Skeleton'
import Spinner from '../components/Spinner'
import EmptyState from '../components/EmptyState'
import ConfirmDialog from '../components/ConfirmDialog'
import { GoalFormModal, HabitFormModal } from '../components/forms'
import { useToast } from '../components/Toast'
import { NotFoundPage } from './ErrorPages'
import useDebounce from '../utils/useDebounce'
import useQueryState from '../utils/useQueryState'
import { formatMoney, toDateInput } from '../utils/format'

export default function GoalDetailPage() {
  const { goalId } = useParams()
  const navigate = useNavigate()
  const toast = useToast()
  const [goal, setGoal] = useState(null)
  const [notFound, setNotFound] = useState(false)
  const [habits, setHabits] = useState(null)
  // Filters and page are in the URL: /goals/1?minDailyReward=1&page=2
  const [query, setQuery] = useQueryState({ search: '', minDailyReward: '', maxDailyReward: '', page: 1 })
  const { page } = query
  const filters = useMemo(
    () => ({ search: query.search, minDailyReward: query.minDailyReward, maxDailyReward: query.maxDailyReward }),
    [query.search, query.minDailyReward, query.maxDailyReward])
  const setPage = (value, replace = false) => setQuery({ page: value }, { replace })
  const [modal, setModal] = useState(null)
  const debouncedFilters = useDebounce(filters)

  useEffect(() => {
    goalsApi.get(goalId)
      .then(setGoal)
      .catch((err) => (err.status === 404 ? setNotFound(true) : toast.error(err.message)))
  }, [goalId, toast])

  const loadHabits = useCallback(async () => {
    try {
      setHabits(await habitsApi.list(goalId, { ...debouncedFilters, page, pageSize: 6 }))
    } catch (err) {
      if (err.status !== 404) toast.error(err.message)
    }
  }, [goalId, debouncedFilters, page, toast])

  useEffect(() => {
    loadHabits()
  }, [loadHabits])

  if (notFound) return <NotFoundPage />
  if (!goal) return <Spinner />

  const updateFilter = (event) => {
    setQuery({ [event.target.name]: event.target.value, page: 1 }, { replace: true })
  }

  const updateGoal = async (form) => {
    setGoal(await goalsApi.update(goal.id, form))
    toast.success('Tikslas atnaujintas.')
  }

  const deleteGoal = async () => {
    await goalsApi.remove(goal.id)
    toast.success('Tikslas ištrintas.')
    navigate('/goals')
  }

  const createHabit = async (form) => {
    await habitsApi.create(goal.id, form)
    toast.success('Įprotis pridėtas.')
    loadHabits()
  }

  const updateHabit = async (form) => {
    await habitsApi.update(goal.id, modal.habit.id, form)
    toast.success('Įprotis atnaujintas.')
    loadHabits()
  }

  const deleteHabit = async () => {
    await habitsApi.remove(goal.id, modal.habit.id)
    toast.success('Įprotis ištrintas.')
    loadHabits()
  }

  const completeToday = async (habit) => {
    try {
      await completionsApi.create(goal.id, habit.id, { date: toDateInput(), note: null })
      toast.success(`„${habit.name}“ pažymėtas šiandien. +${formatMoney(habit.dailyReward)}`)
    } catch (err) {
      // 409 Conflict: this day is already marked.
      if (err.status === 409) toast.info('Šiandien šis įprotis jau pažymėtas.')
      else toast.error(err.message)
    }
  }

  return (
    <>
      <PageHeader
        icon={ListChecks}
        title={goal.name}
        subtitle={goal.description}
        actions={
          <>
            <button type="button" className="btn btn--ghost" onClick={() => setModal({ type: 'edit-goal' })}>
              <Pencil size={18} /> Redaguoti
            </button>
            <button type="button" className="btn btn--ghost" onClick={() => setModal({ type: 'delete-goal' })}>
              <Trash2 size={18} /> Ištrinti
            </button>
            <button type="button" className="btn" onClick={() => setModal({ type: 'create' })}>
              <Plus size={18} /> Naujas įprotis
            </button>
          </>
        }
      >
        <Link to="/goals" className="back-link"><ArrowLeft size={18} /> Visi tikslai</Link>
      </PageHeader>

      <div className="toolbar">
        <div className="field field--grow">
          <label htmlFor="habit-search">Paieška</label>
          <div className="input-with-icon">
            <Search size={18} />
            <input id="habit-search" name="search" type="search" className="input" placeholder="Įpročio pavadinimas"
              value={filters.search} onChange={updateFilter} />
          </div>
        </div>
        <div className="field">
          <label htmlFor="min-reward">Min. atlygis €</label>
          <input id="min-reward" name="minDailyReward" type="number" min="0" step="0.5" className="input"
            value={filters.minDailyReward} onChange={updateFilter} />
        </div>
        <div className="field">
          <label htmlFor="max-reward">Maks. atlygis €</label>
          <input id="max-reward" name="maxDailyReward" type="number" min="0" step="0.5" className="input"
            value={filters.maxDailyReward} onChange={updateFilter} />
        </div>
      </div>

      {!habits ? (
        <Skeleton count={4} height={180} />
      ) : habits.items.length === 0 ? (
        <EmptyState title="Įpročių nėra" text="Pridėkite įprotį, kurį kartosite kasdien šiam tikslui pasiekti." />
      ) : (
        <div className="card-grid">
          {habits.items.map((habit) => (
            <article key={habit.id} className="card card--interactive item-card">
              <div className="item-card__title">
                <h3><Link to={`/goals/${goal.id}/habits/${habit.id}`}>{habit.name}</Link></h3>
              </div>
              <p className="item-card__description">{habit.description || 'Be aprašymo'}</p>
              <div className="item-card__meta">
                <span className="badge badge--accent"><Coins size={14} /> {formatMoney(habit.dailyReward)} / d.</span>
                {habit.weeklyReward !== null && (
                  <span className="badge badge--success"><Gift size={14} /> {formatMoney(habit.weeklyReward)} / sav.</span>
                )}
              </div>
              <div className="item-card__actions">
                <button type="button" className="btn btn--success btn--small" onClick={() => completeToday(habit)}>
                  <CalendarCheck size={16} /> Atlikta šiandien
                </button>
                <div>
                  <Link to={`/goals/${goal.id}/habits/${habit.id}`} className="icon-button" aria-label="Atlikimų istorija">
                    <ArrowRight size={18} />
                  </Link>
                  <button type="button" className="icon-button" aria-label="Redaguoti"
                    onClick={() => setModal({ type: 'edit', habit })}>
                    <Pencil size={18} />
                  </button>
                  <button type="button" className="icon-button icon-button--danger" aria-label="Ištrinti"
                    onClick={() => setModal({ type: 'delete', habit })}>
                    <Trash2 size={18} />
                  </button>
                </div>
              </div>
            </article>
          ))}
        </div>
      )}

      {habits && <Pagination page={page} totalPages={habits.totalPages} totalCount={habits.totalCount} onChange={setPage} />}

      {modal?.type === 'edit-goal' && <GoalFormModal goal={goal} onSave={updateGoal} onClose={() => setModal(null)} />}
      {modal?.type === 'delete-goal' && (
        <ConfirmDialog title="Ištrinti tikslą?" onConfirm={deleteGoal} onClose={() => setModal(null)}
          message={`Tikslas „${goal.name}“ bus ištrintas kartu su visais įpročiais ir atlikimais.`} />
      )}
      {modal?.type === 'create' && <HabitFormModal onSave={createHabit} onClose={() => setModal(null)} />}
      {modal?.type === 'edit' && <HabitFormModal habit={modal.habit} onSave={updateHabit} onClose={() => setModal(null)} />}
      {modal?.type === 'delete' && (
        <ConfirmDialog title="Ištrinti įprotį?" onConfirm={deleteHabit} onClose={() => setModal(null)}
          message={`Įprotis „${modal.habit.name}“ bus ištrintas kartu su atlikimų istorija.`} />
      )}
    </>
  )
}
