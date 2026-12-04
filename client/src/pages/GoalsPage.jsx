import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight, Pencil, Plus, Search, Target, Trash2 } from 'lucide-react'
import { goalsApi } from '../api/endpoints'
import PageHeader from '../components/PageHeader'
import Pagination from '../components/Pagination'
import Skeleton from '../components/Skeleton'
import EmptyState from '../components/EmptyState'
import ConfirmDialog from '../components/ConfirmDialog'
import { GoalFormModal } from '../components/forms'
import { useToast } from '../components/Toast'
import useDebounce from '../utils/useDebounce'
import useQueryState from '../utils/useQueryState'

export default function GoalsPage() {
  const toast = useToast()
  // Page, page size and search are in the URL: /goals?page=2&pageSize=12&search=...
  const [{ search, page, pageSize }, setQuery] = useQueryState({ search: '', page: 1, pageSize: 6 })
  const setPage = (value, replace = false) => setQuery({ page: value }, { replace })
  const [data, setData] = useState(null)
  // Which modal is open: { type: 'create' | 'edit' | 'delete', goal }
  const [modal, setModal] = useState(null)
  const debouncedSearch = useDebounce(search)

  const load = useCallback(async () => {
    try {
      setData(await goalsApi.list({ search: debouncedSearch, page, pageSize }))
    } catch (err) {
      toast.error(err.message)
    }
  }, [debouncedSearch, page, pageSize, toast])

  useEffect(() => {
    load()
  }, [load])

  const changeSearch = (event) => {
    setQuery({ search: event.target.value, page: 1 }, { replace: true })
  }

  const changePageSize = (event) => {
    setQuery({ pageSize: Number(event.target.value), page: 1 })
  }

  const create = async (form) => {
    await goalsApi.create(form)
    toast.success('Tikslas sukurtas.')
    load()
  }

  const update = async (form) => {
    await goalsApi.update(modal.goal.id, form)
    toast.success('Tikslas atnaujintas.')
    load()
  }

  const remove = async () => {
    try {
      await goalsApi.remove(modal.goal.id)
    } catch (err) {
      toast.error(err.message)
      throw err
    }
    toast.success('Tikslas ištrintas.')
    // If the last item of a page was deleted, go one page back.
    if (data.items.length === 1 && page > 1) setPage(page - 1)
    else load()
  }

  return (
    <>
      <PageHeader
        icon={Target}
        title="Mano tikslai"
        subtitle="Dideli tikslai, suskaidyti į kasdienius įpročius."
        actions={
          <button type="button" className="btn" onClick={() => setModal({ type: 'create' })}>
            <Plus size={18} /> Naujas tikslas
          </button>
        }
      />

      <div className="toolbar">
        <div className="field field--grow">
          <label htmlFor="goal-search" className="sr-only">Paieška</label>
          <div className="input-with-icon">
            <Search size={18} />
            <input id="goal-search" type="search" className="input" placeholder="Ieškoti pagal pavadinimą ar aprašymą"
              value={search} onChange={changeSearch} />
          </div>
        </div>
        <div className="field">
          <label htmlFor="goal-page-size" className="sr-only">Įrašų puslapyje</label>
          <select id="goal-page-size" className="input" value={pageSize} onChange={changePageSize}>
            <option value={6}>6 puslapyje</option>
            <option value={12}>12 puslapyje</option>
            <option value={24}>24 puslapyje</option>
          </select>
        </div>
      </div>

      {!data ? (
        <Skeleton count={6} height={170} />
      ) : data.items.length === 0 ? (
        <EmptyState
          title={debouncedSearch ? 'Nieko nerasta' : 'Dar neturite tikslų'}
          text={debouncedSearch ? 'Pabandykite kitą paieškos žodį.' : 'Sukurkite pirmąjį tikslą ir pridėkite jam įpročių.'}
          action={!debouncedSearch && (
            <button type="button" className="btn" onClick={() => setModal({ type: 'create' })}>
              <Plus size={18} /> Sukurti tikslą
            </button>
          )}
        />
      ) : (
        <div className="card-grid">
          {data.items.map((goal) => (
            <article key={goal.id} className="card card--interactive item-card">
              <div className="item-card__title">
                <h3><Link to={`/goals/${goal.id}`}>{goal.name}</Link></h3>
              </div>
              <p className="item-card__description">{goal.description || 'Be aprašymo'}</p>
              <div className="item-card__actions">
                <Link to={`/goals/${goal.id}`} className="btn btn--ghost btn--small">
                  Įpročiai <ArrowRight size={16} />
                </Link>
                <div>
                  <button type="button" className="icon-button" aria-label="Redaguoti"
                    onClick={() => setModal({ type: 'edit', goal })}>
                    <Pencil size={18} />
                  </button>
                  <button type="button" className="icon-button icon-button--danger" aria-label="Ištrinti"
                    onClick={() => setModal({ type: 'delete', goal })}>
                    <Trash2 size={18} />
                  </button>
                </div>
              </div>
            </article>
          ))}
        </div>
      )}

      {data && <Pagination page={page} totalPages={data.totalPages} totalCount={data.totalCount} onChange={setPage} />}

      {modal?.type === 'create' && <GoalFormModal onSave={create} onClose={() => setModal(null)} />}
      {modal?.type === 'edit' && <GoalFormModal goal={modal.goal} onSave={update} onClose={() => setModal(null)} />}
      {modal?.type === 'delete' && (
        <ConfirmDialog
          title="Ištrinti tikslą?"
          message={`Tikslas „${modal.goal.name}“ bus ištrintas kartu su visais jo įpročiais ir atlikimais.`}
          onConfirm={remove}
          onClose={() => setModal(null)}
        />
      )}
    </>
  )
}
