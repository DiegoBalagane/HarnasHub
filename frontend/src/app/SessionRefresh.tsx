import { useEffect, useRef } from 'react'
import { MEMBER_REFRESH_INTERVAL_MS } from '../features/auth/constants'
import { GUEST_ROLE } from '../features/auth/hooks/useIsGuest'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { renewSession } from '../services/sessionRenewal'

/**
 * Re-fetches the caller's role-bearing JWT on app start and when the tab is returned to, so a role change made by
 * a Manager (e.g. Guest -> Player) applies without signing in again. A Guest asks on every return (waiting for a
 * role), a team member at most every few minutes. Renders nothing.
 */
export function SessionRefresh() {
  const isAuthenticated = useAuthStore((state) => state.isAuthenticated)
  const lastRefreshAt = useRef(0)

  useEffect(() => {
    if (!isAuthenticated) return

    function refresh() {
      lastRefreshAt.current = Date.now()
      void renewSession()
    }

    // `focus` and `visibilitychange` usually fire together; renewSession folds them into one request.
    function handleReturn() {
      if (document.visibilityState === 'hidden') return
      const isGuest = useAuthStore.getState().role === GUEST_ROLE
      if (isGuest || Date.now() - lastRefreshAt.current >= MEMBER_REFRESH_INTERVAL_MS) refresh()
    }

    refresh()

    window.addEventListener('focus', handleReturn)
    document.addEventListener('visibilitychange', handleReturn)

    return () => {
      window.removeEventListener('focus', handleReturn)
      document.removeEventListener('visibilitychange', handleReturn)
    }
  }, [isAuthenticated])

  return null
}
