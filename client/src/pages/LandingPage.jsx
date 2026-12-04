import { Link, Navigate } from 'react-router-dom'
import { CalendarCheck, Flame, PiggyBank, Rocket, Target, LogIn } from 'lucide-react'
import { useAuth } from '../auth/AuthContext'

const FEATURES = [
  { icon: Target, title: 'Tikslai ir įpročiai', text: 'Susikurk tikslą ir suskaidyk jį į mažus kasdienius įpročius.' },
  { icon: CalendarCheck, title: 'Kasdienis žymėjimas', text: 'Pažymėk atliktą įprotį vienu paspaudimu ir prirašyk pastabą.' },
  { icon: Flame, title: 'Serijos ir atlygis', text: 'Stebėk streak, gauk dienos atlygį ir savaitės premiją už pilną savaitę.' },
]

export default function LandingPage() {
  const { isAuthenticated } = useAuth()

  if (isAuthenticated) return <Navigate to="/dashboard" replace />

  return (
    <>
      <section className="hero">
        <div className="fade-in">
          <span className="badge badge--accent"><PiggyBank size={16} /> Savęs tobulinimo sistema</span>
          <h1>
            Mažais žingsniais į <span>didelius tikslus</span>
          </h1>
          <p>
            Sek kasdienius įpročius, matyk savo progresą savaitės suvestinėje ir apdovanok save už
            nenutrūkstamas serijas.
          </p>
          <div className="hero__actions">
            <Link to="/register" className="btn"><Rocket size={18} /> Pradėti nemokamai</Link>
            <Link to="/login" className="btn btn--ghost"><LogIn size={18} /> Prisijungti</Link>
          </div>
        </div>
        <img
          src="/images/hero.svg"
          alt="Savaitės kalendorius su pažymėtais įpročiais, augančiu grafiku ir serijos ugnele"
          className="hero__image"
          width="520"
          height="440"
        />
      </section>

      <section className="features" aria-label="Galimybės">
        {FEATURES.map(({ icon: Icon, title, text }) => (
          <article key={title} className="card card--interactive feature">
            <h3><Icon size={22} aria-hidden="true" /> {title}</h3>
            <p className="muted">{text}</p>
          </article>
        ))}
      </section>
    </>
  )
}
