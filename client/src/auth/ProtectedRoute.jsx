import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './AuthContext'
import Spinner from '../components/Spinner'

/**
 * Wraps pages that need a logged-in user (and optionally one of the given roles).
 * This only hides pages in the UI - the real protection is on the server (401/403).
 */
export default function ProtectedRoute({ roles }) {
  const { status, role } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return <Spinner label="Tikrinama sesija..." />
  }

  if (status !== 'authenticated') {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (roles && !roles.includes(role)) {
    return <Navigate to="/forbidden" replace />
  }

  return <Outlet />
}
