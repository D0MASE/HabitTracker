import { useState } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import { Lock, Mail, User, UserPlus } from 'lucide-react'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'

// The same rules as on the server (RegisterRequest), checked here only for faster feedback.
function validate(form) {
  const errors = {}
  if (!/^\S+@\S+\.\S+$/.test(form.email)) errors.email = 'Įveskite teisingą el. paštą.'
  if (!form.nickName.trim()) errors.nickName = 'Įveskite slapyvardį.'
  if (form.password.length < 8) errors.password = 'Slaptažodis turi būti bent 8 simbolių.'
  else if (!/[A-Za-z]/.test(form.password) || !/\d/.test(form.password))
    errors.password = 'Slaptažodyje turi būti bent viena raidė ir vienas skaičius.'
  if (form.password !== form.confirmPassword) errors.confirmPassword = 'Slaptažodžiai nesutampa.'
  return errors
}

export default function RegisterPage() {
  const { register, isAuthenticated } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const [form, setForm] = useState({ email: '', nickName: '', password: '', confirmPassword: '' })
  const [errors, setErrors] = useState({})
  const [serverError, setServerError] = useState('')
  const [busy, setBusy] = useState(false)

  if (isAuthenticated) return <Navigate to="/dashboard" replace />

  const update = (event) => setForm({ ...form, [event.target.name]: event.target.value })

  const submit = async (event) => {
    event.preventDefault()
    const found = validate(form)
    setErrors(found)
    setServerError('')
    if (Object.keys(found).length) return

    setBusy(true)
    try {
      await register({ email: form.email, nickName: form.nickName, password: form.password })
      toast.success('Paskyra sukurta. Sėkmės siekiant tikslų!')
      navigate('/goals', { replace: true })
    } catch (err) {
      setServerError(err.message)
      setBusy(false)
    }
  }

  const field = (name, label, type, Icon, autoComplete) => (
    <div className="field">
      <label htmlFor={name}>{label}</label>
      <div className="input-with-icon">
        <Icon size={18} />
        <input id={name} name={name} type={type} className="input" autoComplete={autoComplete}
          value={form[name]} onChange={update} aria-invalid={Boolean(errors[name])} />
      </div>
      {errors[name] && <span className="field__error">{errors[name]}</span>}
    </div>
  )

  return (
    <div className="auth-layout">
      <img src="/images/auth.svg" alt="Taikinys su strėle centre" className="auth-image" width="400" height="360" />
      <div className="card auth-card fade-in">
        <h1>Registracija</h1>
        <p className="muted">Jau turite paskyrą? <Link to="/login">Prisijunkite</Link></p>

        <form className="form" onSubmit={submit} noValidate>
          {field('email', 'El. paštas', 'email', Mail, 'email')}
          {field('nickName', 'Slapyvardis', 'text', User, 'nickname')}
          {field('password', 'Slaptažodis', 'password', Lock, 'new-password')}
          {field('confirmPassword', 'Pakartokite slaptažodį', 'password', Lock, 'new-password')}

          {serverError && <p className="field__error" role="alert">{serverError}</p>}

          <button type="submit" className="btn btn--block" disabled={busy}>
            <UserPlus size={18} /> {busy ? 'Kuriama...' : 'Sukurti paskyrą'}
          </button>
        </form>
      </div>
    </div>
  )
}
