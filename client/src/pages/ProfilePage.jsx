import { useEffect, useState } from 'react'
import { BadgeCheck, CircleUser } from 'lucide-react'
import { authApi } from '../api/endpoints'
import PageHeader from '../components/PageHeader'
import Spinner from '../components/Spinner'
import { useToast } from '../components/Toast'
import { ROLE_LABELS } from '../utils/format'

export default function ProfilePage() {
  const toast = useToast()
  const [user, setUser] = useState(null)

  useEffect(() => {
    authApi.me().then(setUser).catch((err) => toast.error(err.message))
  }, [toast])

  return (
    <>
      <PageHeader icon={CircleUser} title="Mano profilis" subtitle="Duomenys gaunami iš GET /api/auth/me" />
      {!user ? (
        <Spinner />
      ) : (
        <div className="card profile-card fade-in">
          <h2>{user.nickName}</h2>
          <dl>
            <dt>El. paštas</dt>
            <dd>{user.email}</dd>
            <dt>Rolė</dt>
            <dd><span className="badge"><BadgeCheck size={15} /> {ROLE_LABELS[user.role]}</span></dd>
            <dt>Užsiregistravo</dt>
            <dd>{new Date(user.createdAt).toLocaleDateString('lt-LT', { dateStyle: 'long' })}</dd>
            <dt>ID</dt>
            <dd>{user.id}</dd>
          </dl>
        </div>
      )}
    </>
  )
}
