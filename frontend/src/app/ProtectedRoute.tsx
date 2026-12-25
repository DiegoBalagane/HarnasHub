import type { PropsWithChildren } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useIsGuest } from '../features/auth/hooks/useIsGuest'
import { expiredLoginPath } from '../features/auth/returnTo'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { PendingAccessPage } from './PendingAccessPage'

interface ProtectedRouteProps extends PropsWithChildren {
  /** Guests only ever reach the "pending access" screen; set to false for a page that a Guest may open. */
  requiresTeamAccess?: boolean
}

/** Redirects to /login without a session, and holds Guests on the "pending access" screen. */
export function ProtectedRoute({ children, requiresTeamAccess = true }: ProtectedRouteProps) {
  const isAuthenticated = useAuthStore((state) => state.isAuthenticated)
  const sessionExpired = useAuthStore((state) => state.sessionExpired)
  const isGuest = useIsGuest()
  const { pathname, search } = useLocation()

  if (!isAuthenticated) {
    return <Navigate to={sessionExpired ? expiredLoginPath(pathname + search) : '/login'} replace />
  }

  if (requiresTeamAccess && isGuest) {
    return <PendingAccessPage />
  }

  return children
}
