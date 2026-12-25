/** sessionStorage key of the page to come back to after signing in again. */
export const RETURN_TO_KEY = 'harnashub.returnTo'

/** localStorage flag telling other tabs that the session ended because it expired. */
export const SESSION_EXPIRED_KEY = 'harnashub.sessionExpired'

/** How often a team member's role is re-read when the app regains focus; a Guest asks every time. */
export const MEMBER_REFRESH_INTERVAL_MS = 5 * 60 * 1000
