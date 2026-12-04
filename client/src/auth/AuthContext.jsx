import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { onSessionChange, refreshSession, setAccessToken } from '../api/client'
import { authApi } from '../api/endpoints'

// Global login state. React Context makes it available to every component
// (header menu, protected routes, pages) without passing props down manually.
const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  // 'loading' while we check the refresh cookie on page load.
  const [status, setStatus] = useState('loading')

  useEffect(() => {
    // Keep React state in sync when the API client refreshes or loses the session.
    const unsubscribe = onSessionChange((sessionUser) => {
      setUser(sessionUser)
      setStatus(sessionUser ? 'authenticated' : 'anonymous')
    })

    // After a page reload the access token (in memory) is gone, but the HttpOnly refresh cookie
    // is still there -> silently get a new access token, so the user stays logged in.
    refreshSession().then((data) => {
      if (!data) setStatus('anonymous')
    })

    return unsubscribe
  }, [])

  const login = useCallback(async (email, password) => {
    const data = await authApi.login(email, password)
    setAccessToken(data.accessToken)
    setUser(data.user)
    setStatus('authenticated')
    return data.user
  }, [])

  const register = useCallback(async (form) => {
    await authApi.register(form)
    // Log in right after a successful registration.
    return login(form.email, form.password)
  }, [login])

  const logout = useCallback(async () => {
    try {
      await authApi.logout()
    } finally {
      setAccessToken(null)
      setUser(null)
      setStatus('anonymous')
    }
  }, [])

  const value = useMemo(
    () => ({
      user,
      status,
      isAuthenticated: status === 'authenticated',
      role: user?.role,
      login,
      register,
      logout,
    }),
    [user, status, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
