// Dates are sent to the API as yyyy-MM-dd in the user's LOCAL time zone
// (toISOString() would use UTC and could give yesterday's date late in the evening).
export function toDateInput(date = new Date()) {
  const pad = (n) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

export function addDays(dateString, days) {
  const [y, m, d] = dateString.split('-').map(Number)
  return toDateInput(new Date(y, m - 1, d + days))
}

export function formatDate(dateString, options = { year: 'numeric', month: 'long', day: 'numeric' }) {
  const [y, m, d] = dateString.split('-').map(Number)
  return new Date(y, m - 1, d).toLocaleDateString('lt-LT', options)
}

export function formatMoney(value) {
  return new Intl.NumberFormat('lt-LT', { style: 'currency', currency: 'EUR' }).format(value ?? 0)
}

export const ROLE_LABELS = { User: 'Naudotojas', Moderator: 'Moderatorius', Admin: 'Administratorius' }
