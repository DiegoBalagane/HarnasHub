import { create } from 'zustand'
import { API_ENDPOINTS, API_SETTINGS, STORAGE_KEYS } from '../../../constants'
import { decodeSessionFromToken, type DecodedSession } from '../../../services/jwt'
import { SESSION_EXPIRED_KEY } from '../constants'

interface AuthState {
  userId: string | null
  displayName: string | null
  /** Access level only (Guest/Player/Manager) — see `isCoach` for the independent team-function flag. */
  role: string | null
  /** Whether this account is tagged as the team's Coach, independent of its access level. */
  isCoach: boolean
  avatarUrl: string | null
  /** Not part of the session — loaded from the roster after sign-in, see useSyncOwnNickname. */
  inGameNickname: string | null
  isAuthenticated: boolean
  /** The last session ended because the server rejected it, not because the user signed out. */
  sessionExpired: boolean
  startSession: (session: DecodedSession) => boolean
  setInGameNickname: (nickname: string | null) => void
  clearSession: () => void
  /** Ends a session the server no longer accepts, so the login page can say why. */
  expireSession: () => void
}

/** The stored profile; before the first renewal after an update, the one inside the old token. */
function readSession(): DecodedSession | null {
  const legacyToken = localStorage.getItem(STORAGE_KEYS.accessToken)

  try {
    const stored = JSON.parse(localStorage.getItem(STORAGE_KEYS.session) ?? 'null') as DecodedSession | null
    if (stored?.userId) return stored
  } catch {
    // A damaged entry counts as no session.
  }

  return legacyToken ? decodeSessionFromToken(legacyToken) : null
}

const restoredSession = readSession()

const signedOut = {
  userId: null,
  displayName: null,
  role: null,
  isCoach: false,
  avatarUrl: null,
  inGameNickname: null,
  isAuthenticated: false,
  sessionExpired: false,
}

/** Holds the current session. The token lives in an HttpOnly cookie; localStorage only keeps the profile. */
export const useAuthStore = create<AuthState>((set) => ({
  userId: restoredSession?.userId ?? null,
  displayName: restoredSession?.displayName ?? null,
  role: restoredSession?.role ?? null,
  isCoach: restoredSession?.isCoach ?? false,
  avatarUrl: restoredSession?.avatarUrl ?? null,
  inGameNickname: null,
  isAuthenticated: restoredSession !== null,
  sessionExpired: false,
  startSession: (session) => {
    if (!session?.userId) {
      return false
    }

    localStorage.removeItem(SESSION_EXPIRED_KEY)
    localStorage.setItem(STORAGE_KEYS.session, JSON.stringify(session))
    set((state) => ({
      userId: session.userId,
      displayName: session.displayName,
      role: session.role,
      isCoach: session.isCoach,
      avatarUrl: session.avatarUrl,
      // A session refresh (SessionRefresh runs this on every focus/visibility change) re-decodes the
      // same session — resetting this would wipe it before useSyncOwnNickname gets a chance to
      // re-populate it. Only a genuine sign-in as a different account should clear it.
      inGameNickname: state.userId === session.userId ? state.inGameNickname : null,
      isAuthenticated: true,
      sessionExpired: false,
    }))
    return true
  },
  setInGameNickname: (nickname) => set({ inGameNickname: nickname }),
  clearSession: () => {
    localStorage.removeItem(SESSION_EXPIRED_KEY)
    localStorage.removeItem(STORAGE_KEYS.session)
    localStorage.removeItem(STORAGE_KEYS.accessToken)
    set(signedOut)
    // Only the server can remove an HttpOnly cookie.
    void fetch(`${API_SETTINGS.baseUrl}${API_ENDPOINTS.auth.logout}`, {
      method: 'POST',
      credentials: 'include',
      keepalive: true,
    })?.catch(() => undefined)
  },
  expireSession: () => {
    // Written before the session is removed, so other tabs can tell why it disappeared.
    localStorage.setItem(SESSION_EXPIRED_KEY, '1')
    localStorage.removeItem(STORAGE_KEYS.session)
    localStorage.removeItem(STORAGE_KEYS.accessToken)
    set({ ...signedOut, sessionExpired: true })
  },
}))

// Signing in, out or renewing in one tab applies to the others. `key` is null when storage is cleared as a whole.
window.addEventListener('storage', (event) => {
  if (event.key !== null && event.key !== STORAGE_KEYS.session) return

  const session = readSession()
  if (!session || !useAuthStore.getState().startSession(session)) {
    useAuthStore.setState({
      ...signedOut,
      sessionExpired: localStorage.getItem(SESSION_EXPIRED_KEY) !== null,
    })
  }
})
