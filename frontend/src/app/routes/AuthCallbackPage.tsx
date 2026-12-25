import { useEffect, useRef } from 'react'
import { useNavigate } from 'react-router-dom'
import { takeReturnTo } from '../../features/auth/returnTo'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { renewSession } from '../../services/sessionRenewal'

/** Landing point after the Discord OAuth redirect: the session cookie is already set, so this reads the profile. */
export function AuthCallbackPage() {
  const navigate = useNavigate()
  const handled = useRef(false)

  useEffect(() => {
    if (handled.current) return
    handled.current = true

    void renewSession().then((outcome) => {
      // An existing session still counts: this page may be a reload or a "back" while offline.
      const signedIn = outcome === 'renewed' || useAuthStore.getState().isAuthenticated
      navigate(signedIn ? (takeReturnTo() ?? '/dashboard') : '/login?error=discord_failed', { replace: true })
    })
  }, [navigate])

  return (
    <p role="status" className="text-center text-text-muted">
      Logowanie…
    </p>
  )
}
