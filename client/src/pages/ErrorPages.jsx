import { Link } from 'react-router-dom'
import { ShieldAlert, SearchX } from 'lucide-react'

function ErrorPage({ icon: Icon, code, title, text }) {
  return (
    <div className="empty-state fade-in">
      <Icon size={56} color="var(--color-primary)" style={{ margin: '0 auto 12px' }} aria-hidden="true" />
      <h1>{code}</h1>
      <h3>{title}</h3>
      <p>{text}</p>
      <Link to="/" className="btn">Į pradžią</Link>
    </div>
  )
}

export function NotFoundPage() {
  return <ErrorPage icon={SearchX} code="404" title="Puslapis nerastas" text="Tokio puslapio nėra arba jis buvo ištrintas." />
}

export function ForbiddenPage() {
  return <ErrorPage icon={ShieldAlert} code="403" title="Prieiga draudžiama" text="Jūsų rolė neturi teisės matyti šio puslapio." />
}
