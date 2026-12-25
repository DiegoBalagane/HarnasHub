import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Button } from '../../components/ui/Button'
import { takeReturnTo } from '../../features/auth/returnTo'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { renewSession } from '../../services/sessionRenewal'

/** Landing point after the Discord OAuth redirect: the session cookie is already set, so this reads the profile. */
export function AuthCallbackPage() {
  const navigate = useNavigate()
  const handled = useRef(false)
  const [isUnavailable, setUnavailable] = useState(false)

  const finish = useCallback(() => {
    setUnavailable(false)
    void renewSession().then((outcome) => {
      // An existing session still counts: this page may be a reload or a "back" while offline.
      const signedIn = outcome === 'renewed' || useAuthStore.getState().isAuthenticated

      if (signedIn) navigate(takeReturnTo() ?? '/dashboard', { replace: true })
      else if (outcome === 'expired') navigate('/login?error=discord_failed', { replace: true })
      // The sign-in itself worked; only reading the profile has to be repeated.
      else setUnavailable(true)
    })
  }, [navigate])

  useEffect(() => {
    if (handled.current) return
    handled.current = true
    finish()
  }, [finish])

  if (isUnavailable) {
    return (
      <div role="alert" className="flex flex-col items-center gap-3 text-center text-text-muted">
        <p>Nie udało się dokończyć logowania. Sprawdź połączenie.</p>
        <Button size="sm" onClick={finish}>
          Spróbuj ponownie
        </Button>
      </div>
    )
  }

  return (
    <p role="status" className="text-center text-text-muted">
      Logowanie…
    </p>
  )
}
