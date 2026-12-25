import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import { useListLimitStore } from './useListLimitStore'

/** Banner shown when a list reached the server's maximum; it goes away on dismiss or navigation. */
export function ListLimitNotice() {
  const limit = useListLimitStore((state) => state.limit)
  const dismiss = useListLimitStore((state) => state.dismiss)
  const { pathname } = useLocation()

  useEffect(() => dismiss, [pathname, dismiss])

  if (limit === null) return null

  return (
    <div
      role="status"
      className="flex items-center justify-between gap-3 rounded-md border border-neutral-700 bg-neutral-900 px-4 py-2 text-sm text-neutral-300"
    >
      <span>Lista osiągnęła limit {limit} pozycji — starsze lub dalsze mogą nie być widoczne.</span>
      <button type="button" onClick={dismiss} className="shrink-0 text-neutral-400 hover:text-white">
        Zamknij
      </button>
    </div>
  )
}
