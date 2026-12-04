import { useState } from 'react'
import { Link, NavLink, useNavigate } from 'react-router-dom'
import {
  Home, LayoutDashboard, LogIn, LogOut, Menu, ShieldCheck, Target, UserCircle, UserPlus, Users, X,
} from 'lucide-react'
import { useAuth } from '../auth/AuthContext'
import { useToast } from './Toast'

export default function Header() {
  const { isAuthenticated, role, user, logout } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  // Mobile menu (hamburger) open / closed.
  const [menuOpen, setMenuOpen] = useState(false)
  const closeMenu = () => setMenuOpen(false)

  const handleLogout = async () => {
    closeMenu()
    await logout()
    toast.info('Atsijungėte.')
    navigate('/')
  }

  const links = isAuthenticated
    ? [
        { to: '/dashboard', label: 'Suvestinė', icon: LayoutDashboard },
        { to: '/goals', label: 'Tikslai', icon: Target },
        ...(role === 'Moderator' || role === 'Admin'
          ? [{ to: '/moderation', label: 'Moderavimas', icon: ShieldCheck }]
          : []),
        ...(role === 'Admin' ? [{ to: '/admin/users', label: 'Vartotojai', icon: Users }] : []),
        { to: '/profile', label: user?.nickName ?? 'Profilis', icon: UserCircle },
      ]
    : [
        { to: '/', label: 'Pradžia', icon: Home, end: true },
        { to: '/login', label: 'Prisijungti', icon: LogIn },
        { to: '/register', label: 'Registruotis', icon: UserPlus },
      ]

  return (
    <header className="site-header">
      <div className="container site-header__inner">
        <Link to={isAuthenticated ? '/dashboard' : '/'} className="brand" onClick={closeMenu}>
          <img src="/favicon.svg" alt="" className="brand__logo" />
          <span>Self Improvement <strong>Tracker</strong></span>
        </Link>

        <button
          type="button"
          className="hamburger"
          aria-label={menuOpen ? 'Uždaryti meniu' : 'Atidaryti meniu'}
          aria-expanded={menuOpen}
          aria-controls="main-nav"
          onClick={() => setMenuOpen((open) => !open)}
        >
          {menuOpen ? <X size={26} /> : <Menu size={26} />}
        </button>

        <nav id="main-nav" className={`main-nav ${menuOpen ? 'main-nav--open' : ''}`}>
          {links.map(({ to, label, icon: Icon, end }) => (
            <NavLink key={to} to={to} end={end} className="main-nav__link" onClick={closeMenu}>
              <Icon size={18} aria-hidden="true" />
              {label}
            </NavLink>
          ))}
          {isAuthenticated && (
            <button type="button" className="main-nav__link main-nav__logout" onClick={handleLogout}>
              <LogOut size={18} aria-hidden="true" />
              Atsijungti
            </button>
          )}
        </nav>
      </div>
    </header>
  )
}
