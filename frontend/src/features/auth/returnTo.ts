import { RETURN_TO_KEY } from './constants'

/**
 * Accepts only a path inside this app: one leading slash. `//host` and `/\host` are read by browsers as another
 * site, and so is a path with a backslash or a control character, which they rewrite or drop.
 */
export function safeReturnTo(value: string | null): string | null {
  if (!value || !value.startsWith('/') || value.startsWith('//')) return null
  // eslint-disable-next-line no-control-regex
  if (/[\\\u0000-\u001f]/.test(value)) return null
  return /^\/(login|auth)([/?#]|$)/.test(value) ? null : value
}

/** The login address shown after the session expired on `path`. */
export function expiredLoginPath(path: string): string {
  const params = new URLSearchParams({ reason: 'expired' })
  if (safeReturnTo(path)) params.set('returnTo', path)
  return `/login?${params.toString()}`
}

/** Keeps the page to return to across the trip to Discord, or forgets an older one. */
export function rememberReturnTo(path: string | null) {
  const safe = safeReturnTo(path)
  if (safe) sessionStorage.setItem(RETURN_TO_KEY, safe)
  else sessionStorage.removeItem(RETURN_TO_KEY)
}

/** The remembered page, if any; it is used once. */
export function takeReturnTo(): string | null {
  const path = safeReturnTo(sessionStorage.getItem(RETURN_TO_KEY))
  sessionStorage.removeItem(RETURN_TO_KEY)
  return path
}
