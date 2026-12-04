import { useCallback, useMemo, useRef } from 'react'
import { useSearchParams } from 'react-router-dom'

/**
 * List state (page, search, filters) kept in the URL query string, e.g. /goals?page=2&search=bėgimas.
 * The link can be copied or refreshed and the browser Back button returns to the previous page.
 *
 * `defaults` gives every key and its default value; a number default means the value is a number.
 * Values equal to the default are not written to the URL, so /goals stays clean.
 */
export default function useQueryState(defaults) {
  const [params, setParams] = useSearchParams()
  const defaultsRef = useRef(defaults)
  const key = params.toString()

  const values = useMemo(() => {
    const result = {}
    for (const [name, fallback] of Object.entries(defaultsRef.current)) {
      const raw = params.get(name)
      if (raw === null) {
        result[name] = fallback
      } else if (typeof fallback === 'number') {
        const number = Number(raw)
        result[name] = Number.isInteger(number) && number > 0 ? number : fallback
      } else {
        result[name] = raw
      }
    }
    return result
    // `key` changes exactly when the query string changes.
  }, [key])

  // Several keys are changed in one call (e.g. new search + back to page 1).
  // `replace` is used while typing, so every keystroke does not add a history entry.
  const update = useCallback((patch, { replace = false } = {}) => {
    setParams((previous) => {
      const next = new URLSearchParams(previous)
      for (const [name, value] of Object.entries(patch)) {
        if (value === '' || value === null || value === undefined || value === defaultsRef.current[name]) {
          next.delete(name)
        } else {
          next.set(name, String(value))
        }
      }
      return next
    }, { replace })
  }, [setParams])

  return [values, update]
}
