import { API_ENDPOINTS, API_SETTINGS, STORAGE_KEYS } from '../constants'

/** Only the server can remove the HttpOnly cookie, so a sign-out it has not confirmed is remembered and sent again. */
export function sendLogout() {
  localStorage.setItem(STORAGE_KEYS.logoutPending, '1')
  // Another account signing in on this tab must not be handed this one's jobs.
  sessionStorage.removeItem(STORAGE_KEYS.jobSlots)

  void fetch(`${API_SETTINGS.baseUrl}${API_ENDPOINTS.auth.logout}`, {
    method: 'POST',
    credentials: 'include',
    keepalive: true,
  })
    ?.then((response) => {
      if (response.ok) localStorage.removeItem(STORAGE_KEYS.logoutPending)
    })
    .catch(() => undefined)
}

/** Forgets an unsent sign-out, because a new sign-in replaced the cookie it was meant for. */
export function cancelPendingLogout() {
  localStorage.removeItem(STORAGE_KEYS.logoutPending)
}

/** Sends a sign-out that failed earlier (offline). Not on the sign-in landing page, where the cookie is already new. */
export function retryPendingLogout() {
  if (!localStorage.getItem(STORAGE_KEYS.logoutPending)) return

  if (window.location.pathname === '/auth/callback') cancelPendingLogout()
  else sendLogout()
}
