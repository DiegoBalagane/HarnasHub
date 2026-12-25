import { useEffect, useRef } from 'react'
import { useNavigate } from 'react-router-dom'
import { takeReturnTo } from '../../features/auth/returnTo'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'

/** Landing point after the Discord OAuth redirect: reads the JWT from the URL fragment and starts the session. */
export function AuthCallbackPage() {
  const loginWithToken = useAuthStore((state) => state.loginWithToken)
  const navigate = useNavigate()
  const handled = useRef(false)

  useEffect(() => {
    if (handled.current) return
    handled.current = true

    const token = new URLSearchParams(window.location.hash.slice(1)).get('token')
    // Without a usable token an existing session still counts: this page may be a reload or a "back".
    const signedIn = (token !== null && loginWithToken(token)) || useAuthStore.getState().isAuthenticated

    navigate(signedIn ? (takeReturnTo() ?? '/dashboard') : '/login?error=discord_failed', { replace: true })
  }, [loginWithToken, navigate])

  return (
    <p role="status" className="text-center text-text-muted">
      Logowanie…
    </p>
  )
}
