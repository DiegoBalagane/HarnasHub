import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { API_ENDPOINTS, API_SETTINGS, STORAGE_KEYS } from '../constants'

/** `renewed`: a valid token is stored. `expired`: the session is over. `unavailable`: ask again later. */
export type RenewalOutcome = 'renewed' | 'expired' | 'unavailable'

let pending: Promise<RenewalOutcome> | null = null

/** Re-issues the stored token. Callers that arrive while a request is running share its answer. */
export function renewSession(): Promise<RenewalOutcome> {
  pending ??= renew().finally(() => {
    pending = null
  })
  return pending
}

// Only a 401 from this call ends the session: no network, 429 or 5xx says nothing about the token.
async function renew(): Promise<RenewalOutcome> {
  const token = localStorage.getItem(STORAGE_KEYS.accessToken)
  if (!token) return 'expired'

  // Signing in or out while the request was running wins over its answer.
  const superseded = (): RenewalOutcome | null => {
    const current = localStorage.getItem(STORAGE_KEYS.accessToken)
    if (current === token) return null
    return current ? 'renewed' : 'expired'
  }

  try {
    const response = await fetch(`${API_SETTINGS.baseUrl}${API_ENDPOINTS.auth.refresh}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
      body: '{}',
    })

    if (response.status === 401) {
      const outcome = superseded()
      if (outcome) return outcome
      useAuthStore.getState().expireSession()
      return 'expired'
    }

    if (!response.ok) return 'unavailable'

    const session = (await response.json()) as { accessToken: string }

    return (
      superseded() ??
      (useAuthStore.getState().loginWithToken(session.accessToken) ? 'renewed' : 'unavailable')
    )
  } catch {
    return 'unavailable'
  }
}
