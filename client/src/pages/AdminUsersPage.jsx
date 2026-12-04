import { useCallback, useEffect, useState } from 'react'
import { Search, Trash2, Users } from 'lucide-react'
import { adminApi } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import PageHeader from '../components/PageHeader'
import Pagination from '../components/Pagination'
import Skeleton from '../components/Skeleton'
import EmptyState from '../components/EmptyState'
import ConfirmDialog from '../components/ConfirmDialog'
import { useToast } from '../components/Toast'
import useDebounce from '../utils/useDebounce'
import useQueryState from '../utils/useQueryState'
import { ROLE_LABELS } from '../utils/format'

const ROLES = Object.keys(ROLE_LABELS)

/** Admin only: user list, role changes and deletion. */
export default function AdminUsersPage() {
  const { user: currentUser } = useAuth()
  const toast = useToast()
  const [{ search, role: roleFilter, page }, setQuery] = useQueryState({ search: '', role: '', page: 1 })
  const setPage = (value, replace = false) => setQuery({ page: value }, { replace })
  const [data, setData] = useState(null)
  const [toDelete, setToDelete] = useState(null)
  const debouncedSearch = useDebounce(search)

  const load = useCallback(async () => {
    try {
      setData(await adminApi.users({ search: debouncedSearch, role: roleFilter, page, pageSize: 10 }))
    } catch (err) {
      toast.error(err.message)
    }
  }, [debouncedSearch, roleFilter, page, toast])

  useEffect(() => {
    load()
  }, [load])

  const changeRole = async (user, role) => {
    try {
      await adminApi.changeRole(user.id, role)
      toast.success(`${user.nickName} dabar yra ${ROLE_LABELS[role].toLowerCase()}. Jo sesijos uždarytos.`)
      load()
    } catch (err) {
      toast.error(err.message)
    }
  }

  const remove = async () => {
    await adminApi.removeUser(toDelete.id)
    toast.success('Naudotojas ištrintas.')
    load()
  }

  return (
    <>
      <PageHeader icon={Users} title="Naudotojai" subtitle="Rolių valdymas ir paskyrų šalinimas." />

      <div className="toolbar">
        <div className="field field--grow">
          <label htmlFor="user-search" className="sr-only">Paieška</label>
          <div className="input-with-icon">
            <Search size={18} />
            <input id="user-search" type="search" className="input" placeholder="El. paštas arba slapyvardis"
              value={search} onChange={(event) => setQuery({ search: event.target.value, page: 1 }, { replace: true })} />
          </div>
        </div>
        <div className="field">
          <label htmlFor="role-filter" className="sr-only">Rolė</label>
          <select id="role-filter" className="input" value={roleFilter}
            onChange={(event) => setQuery({ role: event.target.value, page: 1 })}>
            <option value="">Visos rolės</option>
            {ROLES.map((role) => <option key={role} value={role}>{ROLE_LABELS[role]}</option>)}
          </select>
        </div>
      </div>

      {!data ? (
        <Skeleton count={1} height={360} />
      ) : data.items.length === 0 ? (
        <EmptyState title="Naudotojų nerasta" />
      ) : (
        <div className="table-wrap fade-in">
          <table className="table">
            <thead>
              <tr>
                <th>Naudotojas</th>
                <th>El. paštas</th>
                <th>Rolė</th>
                <th>Sukurta</th>
                <th aria-label="Veiksmai" />
              </tr>
            </thead>
            <tbody>
              {data.items.map((user) => {
                const isMe = user.id === currentUser?.id
                return (
                  <tr key={user.id}>
                    <td><strong>{user.nickName}</strong>{isMe && <span className="badge" style={{ marginLeft: 8 }}>Jūs</span>}</td>
                    <td className="muted">{user.email}</td>
                    <td>
                      <label htmlFor={`role-${user.id}`} className="sr-only">Rolė</label>
                      <select id={`role-${user.id}`} className="input" value={user.role} disabled={isMe}
                        onChange={(event) => changeRole(user, event.target.value)}>
                        {ROLES.map((role) => <option key={role} value={role}>{ROLE_LABELS[role]}</option>)}
                      </select>
                    </td>
                    <td className="muted">{new Date(user.createdAt).toLocaleDateString('lt-LT')}</td>
                    <td style={{ textAlign: 'right' }}>
                      <button type="button" className="icon-button icon-button--danger" aria-label="Ištrinti"
                        disabled={isMe} onClick={() => setToDelete(user)}>
                        <Trash2 size={18} />
                      </button>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      {data && <Pagination page={page} totalPages={data.totalPages} totalCount={data.totalCount} onChange={setPage} />}

      {toDelete && (
        <ConfirmDialog title="Ištrinti naudotoją?" onConfirm={remove} onClose={() => setToDelete(null)}
          message={`Naudotojas „${toDelete.nickName}“ ir visi jo duomenys bus ištrinti negrįžtamai.`} />
      )}
    </>
  )
}
