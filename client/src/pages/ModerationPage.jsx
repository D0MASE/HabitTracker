import { useCallback, useEffect, useState } from 'react'
import { Search, ShieldCheck, Trash2, UserRound } from 'lucide-react'
import { moderationApi } from '../api/endpoints'
import PageHeader from '../components/PageHeader'
import Pagination from '../components/Pagination'
import Skeleton from '../components/Skeleton'
import EmptyState from '../components/EmptyState'
import ConfirmDialog from '../components/ConfirmDialog'
import { useToast } from '../components/Toast'
import useDebounce from '../utils/useDebounce'
import useQueryState from '../utils/useQueryState'

/** Moderator / Admin: goals of ALL users, with removal of inappropriate ones. */
export default function ModerationPage() {
  const toast = useToast()
  const [{ search, page }, setQuery] = useQueryState({ search: '', page: 1 })
  const setPage = (value, replace = false) => setQuery({ page: value }, { replace })
  const [data, setData] = useState(null)
  const [toDelete, setToDelete] = useState(null)
  const debouncedSearch = useDebounce(search)

  const load = useCallback(async () => {
    try {
      setData(await moderationApi.goals({ search: debouncedSearch, page, pageSize: 10 }))
    } catch (err) {
      toast.error(err.message)
    }
  }, [debouncedSearch, page, toast])

  useEffect(() => {
    load()
  }, [load])

  const remove = async () => {
    await moderationApi.removeGoal(toDelete.id)
    toast.success('Tikslas pašalintas.')
    load()
  }

  return (
    <>
      <PageHeader icon={ShieldCheck} title="Moderavimas" subtitle="Visų naudotojų tikslai. Netinkamus galima pašalinti." />

      <div className="toolbar">
        <div className="field field--grow">
          <label htmlFor="moderation-search" className="sr-only">Paieška</label>
          <div className="input-with-icon">
            <Search size={18} />
            <input id="moderation-search" type="search" className="input" placeholder="Ieškoti tikslų"
              value={search} onChange={(event) => setQuery({ search: event.target.value, page: 1 }, { replace: true })} />
          </div>
        </div>
      </div>

      {!data ? (
        <Skeleton count={1} height={360} />
      ) : data.items.length === 0 ? (
        <EmptyState title="Tikslų nerasta" />
      ) : (
        <div className="table-wrap fade-in">
          <table className="table">
            <thead>
              <tr>
                <th>ID</th>
                <th>Tikslas</th>
                <th>Savininkas</th>
                <th aria-label="Veiksmai" />
              </tr>
            </thead>
            <tbody>
              {data.items.map((goal) => (
                <tr key={goal.id}>
                  <td className="muted">{goal.id}</td>
                  <td>
                    <strong>{goal.name}</strong>
                    {goal.description && <div className="muted">{goal.description}</div>}
                  </td>
                  <td><span className="badge badge--muted"><UserRound size={14} /> {goal.ownerNickName}</span></td>
                  <td style={{ textAlign: 'right' }}>
                    <button type="button" className="icon-button icon-button--danger" aria-label="Pašalinti"
                      onClick={() => setToDelete(goal)}>
                      <Trash2 size={18} />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {data && <Pagination page={page} totalPages={data.totalPages} totalCount={data.totalCount} onChange={setPage} />}

      {toDelete && (
        <ConfirmDialog title="Pašalinti tikslą?" confirmLabel="Pašalinti" onConfirm={remove} onClose={() => setToDelete(null)}
          message={`Naudotojo „${toDelete.ownerNickName}“ tikslas „${toDelete.name}“ bus pašalintas su visais įpročiais.`} />
      )}
    </>
  )
}
