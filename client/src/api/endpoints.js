// One function per API endpoint, so pages do not build URLs themselves.
import { api } from './client'

export const authApi = {
  login: (email, password) =>
    api('/api/auth/login', { method: 'POST', body: { email, password }, retryOnUnauthorized: false }),
  register: (data) => api('/api/auth/register', { method: 'POST', body: data, retryOnUnauthorized: false }),
  logout: () => api('/api/auth/logout', { method: 'POST', retryOnUnauthorized: false }),
  me: () => api('/api/auth/me'),
}

export const goalsApi = {
  list: (query) => api('/api/goals', { query }),
  get: (goalId) => api(`/api/goals/${goalId}`),
  create: (data) => api('/api/goals', { method: 'POST', body: data }),
  update: (goalId, data) => api(`/api/goals/${goalId}`, { method: 'PUT', body: data }),
  remove: (goalId) => api(`/api/goals/${goalId}`, { method: 'DELETE' }),
}

export const habitsApi = {
  list: (goalId, query) => api(`/api/goals/${goalId}/habits`, { query }),
  get: (goalId, habitId) => api(`/api/goals/${goalId}/habits/${habitId}`),
  create: (goalId, data) => api(`/api/goals/${goalId}/habits`, { method: 'POST', body: data }),
  update: (goalId, habitId, data) => api(`/api/goals/${goalId}/habits/${habitId}`, { method: 'PUT', body: data }),
  remove: (goalId, habitId) => api(`/api/goals/${goalId}/habits/${habitId}`, { method: 'DELETE' }),
}

const completionsUrl = (goalId, habitId) => `/api/goals/${goalId}/habits/${habitId}/completions`

export const completionsApi = {
  list: (goalId, habitId, query) => api(completionsUrl(goalId, habitId), { query }),
  create: (goalId, habitId, data) => api(completionsUrl(goalId, habitId), { method: 'POST', body: data }),
  update: (goalId, habitId, completionId, data) =>
    api(`${completionsUrl(goalId, habitId)}/${completionId}`, { method: 'PUT', body: data }),
  remove: (goalId, habitId, completionId) =>
    api(`${completionsUrl(goalId, habitId)}/${completionId}`, { method: 'DELETE' }),
}

export const dashboardApi = {
  get: (date) => api('/api/dashboard', { query: { date } }),
}

export const moderationApi = {
  goals: (query) => api('/api/moderation/goals', { query }),
  removeGoal: (goalId) => api(`/api/moderation/goals/${goalId}`, { method: 'DELETE' }),
}

export const adminApi = {
  users: (query) => api('/api/admin/users', { query }),
  changeRole: (userId, role) => api(`/api/admin/users/${userId}/role`, { method: 'PUT', body: { role } }),
  removeUser: (userId) => api(`/api/admin/users/${userId}`, { method: 'DELETE' }),
}
