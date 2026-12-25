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
      className="flex items-center justify-between gap-3 rounded-xl bg-surface-card py-1 pr-1 pl-4 text-sm text-text-muted"
    >
      <span>Lista osiągnęła limit {limit} pozycji — starsze lub dalsze mogą nie być widoczne.</span>
      <button
        type="button"
        onClick={dismiss}
        className="min-h-11 shrink-0 rounded-lg px-3 hover:bg-surface-raised hover:text-text"
      >
        Zamknij
      </button>
    </div>
  )
}
