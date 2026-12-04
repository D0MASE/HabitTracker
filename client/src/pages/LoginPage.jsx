import { useState } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Lock, LogIn, Mail } from 'lucide-react'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'

const DEMO_ACCOUNTS = [
  ['demo@habittracker.lt', 'User'],
  ['moderatorius@habittracker.lt', 'Moderator'],
  ['admin@habittracker.lt', 'Admin'],
]

export default function LoginPage() {
  const { login, isAuthenticated } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const location = useLocation()
  const [form, setForm] = useState({ email: '', password: '' })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  if (isAuthenticated) return <Navigate to="/dashboard" replace />

  const update = (event) => setForm({ ...form, [event.target.name]: event.target.value })

  const submit = async (event) => {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const user = await login(form.email, form.password)
      toast.success(`Sveiki sugrįžę, ${user.nickName}!`)
      navigate(location.state?.from ?? '/dashboard', { replace: true })
    } catch (err) {
      setError(err.message)
      setBusy(false)
    }
  }

  return (
    <div className="auth-layout">
      <img src="/images/auth.svg" alt="Taikinys su strėle centre" className="auth-image" width="400" height="360" />
      <div className="card auth-card fade-in">
        <h1>Prisijungimas</h1>
        <p className="muted">Neturite paskyros? <Link to="/register">Registruokitės</Link></p>

        <form className="form" onSubmit={submit} noValidate>
          <div className="field">
            <label htmlFor="email">El. paštas</label>
            <div className="input-with-icon">
              <Mail size={18} />
              <input id="email" name="email" type="email" className="input" autoComplete="email"
                value={form.email} onChange={update} required />
            </div>
          </div>
          <div className="field">
            <label htmlFor="password">Slaptažodis</label>
            <div className="input-with-icon">
              <Lock size={18} />
              <input id="password" name="password" type="password" className="input" autoComplete="current-password"
                value={form.password} onChange={update} required />
            </div>
          </div>

          {error && <p className="field__error" role="alert">{error}</p>}

          <button type="submit" className="btn btn--block" disabled={busy || !form.email || !form.password}>
            <LogIn size={18} /> {busy ? 'Jungiamasi...' : 'Prisijungti'}
          </button>
        </form>

        <div className="demo-accounts">
          Testinės paskyros:{' '}
          {DEMO_ACCOUNTS.map(([email, role], index) => (
            <span key={email}>
              {index > 0 && ', '}
              <button type="button" onClick={() => setForm({ ...form, email })}>{role}</button>
            </span>
          ))}
        </div>
      </div>
    </div>
  )
}
