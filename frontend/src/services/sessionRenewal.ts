import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { API_ENDPOINTS, API_SETTINGS, STORAGE_KEYS } from '../constants'
import type { DecodedSession } from './jwt'
import { sendLogout } from './logout'

/** `renewed`: the cookie is fresh. `expired`: the session is over. `unavailable`: ask again later. */
export type RenewalOutcome = 'renewed' | 'expired' | 'unavailable'

let pending: Promise<RenewalOutcome> | null = null

/** Re-issues the session cookie. Callers that arrive while a request is running share its answer. */
export function renewSession(): Promise<RenewalOutcome> {
  pending ??= renew().finally(() => {
    pending = null
  })
  return pending
}

/** Token of an app version from before the session cookie, until the first renewal replaces it. */
export function legacyToken(): string | null {
  return localStorage.getItem(STORAGE_KEYS.accessToken)
}

// Only a 401 from this call ends the session: no network, 429 or 5xx says nothing about it.
async function renew(): Promise<RenewalOutcome> {
  const before = localStorage.getItem(STORAGE_KEYS.session)
  const token = legacyToken()

  // Signing in or out while the request was running wins over its answer.
  const superseded = (): RenewalOutcome | null => {
    const current = localStorage.getItem(STORAGE_KEYS.session)
    // A session from before the cookie has no stored profile, only the token that a sign-out removes.
    if (current === before && legacyToken() === token) return null
    return current ? 'renewed' : 'expired'
  }

  try {
    const response = await fetch(`${API_SETTINGS.baseUrl}${API_ENDPOINTS.auth.refresh}`, {
      method: 'POST',
      credentials: 'include',
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: '{}',
    })

    if (response.status === 401) {
      const outcome = superseded()
      if (outcome) return outcome
      // Without an earlier session (a failed sign-in) there is nothing that could have expired.
      if (before || token) useAuthStore.getState().expireSession()
      return 'expired'
    }

    if (!response.ok) return 'unavailable'

    const session = (await response.json()) as DecodedSession
    const outcome = superseded()
    if (outcome) {
      // Signed out while this was running: the answer has just set the cookie again.
      if (outcome === 'expired') sendLogout()
      return outcome
    }

    if (!useAuthStore.getState().startSession(session)) return 'unavailable'
    localStorage.removeItem(STORAGE_KEYS.accessToken)
    return 'renewed'
  } catch {
    return 'unavailable'
  }
}
