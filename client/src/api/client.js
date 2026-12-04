// Thin wrapper around fetch for the HabitTracker API.
//
// Token handling:
//  - the access token (JWT, 15 min) is kept only in memory (this module), never in localStorage,
//    so a malicious script injected into the page cannot read it from storage;
//  - the refresh token is an HttpOnly cookie: the browser sends it to /api/auth/* by itself
//    and JavaScript cannot read it at all;
//  - when a request gets 401 (access token expired), the client calls /api/auth/refresh once,
//    stores the new access token and repeats the original request. The user does not notice.

const API_URL = import.meta.env.VITE_API_URL ?? ''

let accessToken = null
let refreshPromise = null
const sessionListeners = new Set()

export class ApiError extends Error {
  constructor(status, problem) {
    super(problemMessage(status, problem))
    this.status = status
    this.problem = problem
  }
}

// ProblemDetails (RFC 9457) -> one readable message.
function problemMessage(status, problem) {
  if (problem?.errors) {
    const first = Object.values(problem.errors).flat()[0]
    if (first) return first
  }
  if (problem?.detail) return problem.detail
  if (status === 401) return 'Reikia prisijungti iš naujo.'
  if (status === 403) return 'Neturite teisių šiam veiksmui.'
  if (status === 404) return 'Įrašas nerastas.'
  if (status === 429) return 'Per daug bandymų. Palaukite minutę.'
  if (status >= 500) return 'Serverio klaida. Bandykite vėliau.'
  return problem?.title ?? 'Įvyko klaida.'
}

/** Called with the user object after a refresh, or with null when the session ended. */
export function onSessionChange(listener) {
  sessionListeners.add(listener)
  return () => sessionListeners.delete(listener)
}

export function setAccessToken(token) {
  accessToken = token
}

/**
 * Gets a new access token using the refresh cookie.
 * Several requests may fail with 401 at the same time - they all wait for ONE refresh call,
 * because a second call with the same (already rotated) cookie would look like token theft
 * and the server would close the session.
 */
export function refreshSession() {
  if (!refreshPromise) {
    refreshPromise = fetch(`${API_URL}/api/auth/refresh`, { method: 'POST', credentials: 'include' })
      .then(async (response) => {
        if (!response.ok) {
          accessToken = null
          sessionListeners.forEach((listener) => listener(null))
          return null
        }
        const data = await response.json()
        accessToken = data.accessToken
        sessionListeners.forEach((listener) => listener(data.user))
        return data
      })
      .catch(() => null)
      .finally(() => {
        refreshPromise = null
      })
  }
  return refreshPromise
}

/**
 * api('/api/goals', { method: 'POST', body: {...} })
 * Returns parsed JSON (or null for 204). Throws ApiError for 4xx/5xx.
 */
export async function api(path, { method = 'GET', body, query, retryOnUnauthorized = true } = {}) {
  const url = new URL(`${API_URL}${path}`, window.location.origin)
  if (query) {
    Object.entries(query).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== '') url.searchParams.set(key, value)
    })
  }

  const headers = { Accept: 'application/json' }
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`

  let response
  try {
    response = await fetch(url, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
      credentials: 'include',
    })
  } catch {
    throw new ApiError(0, { detail: 'Nepavyko prisijungti prie serverio.' })
  }

  if (response.status === 401 && retryOnUnauthorized && !path.startsWith('/api/auth/login')) {
    const refreshed = await refreshSession()
    if (refreshed) {
      return api(path, { method, body, query, retryOnUnauthorized: false })
    }
  }

  if (response.status === 204) return null

  const isJson = response.headers.get('content-type')?.includes('json')
  const data = isJson ? await response.json() : null

  if (!response.ok) throw new ApiError(response.status, data)
  return data
}
