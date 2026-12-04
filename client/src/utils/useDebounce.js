import { useEffect, useState } from 'react'

// Returns the value only after the user stopped typing for `delay` ms (fewer API calls while searching).
export default function useDebounce(value, delay = 350) {
  const [debounced, setDebounced] = useState(value)

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay)
    return () => clearTimeout(timer)
  }, [value, delay])

  return debounced
}
