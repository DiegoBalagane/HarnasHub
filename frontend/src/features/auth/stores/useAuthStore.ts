import { create } from 'zustand'
import { STORAGE_KEYS } from '../../../constants'
import { decodeSessionFromToken } from '../../../services/jwt'
import { SESSION_EXPIRED_KEY } from '../constants'

interface AuthState {
  userId: string | null
  displayName: string | null
  /** Access level only (Guest/Player/Manager) — see `isCoach` for the independent team-function flag. */
  role: string | null
  /** Whether this account is tagged as the team's Coach, independent of its access level. */
  isCoach: boolean
  avatarUrl: string | null
  /** Not part of the JWT — loaded from the roster after sign-in, see useSyncOwnNickname. */
  inGameNickname: string | null
  isAuthenticated: boolean
  /** The last session ended because the server rejected it, not because the user signed out. */
  sessionExpired: boolean
  loginWithToken: (token: string) => boolean
  setInGameNickname: (nickname: string | null) => void
  clearSession: () => void
  /** Ends a session the server no longer accepts, so the login page can say why. */
  expireSession: () => void
}

const existingToken = localStorage.getItem(STORAGE_KEYS.accessToken)
const restoredSession = existingToken ? decodeSessionFromToken(existingToken) : null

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

/** Holds the current session. The JWT (from Discord OAuth) is the source of truth in localStorage; every other field is decoded from it. */
export const useAuthStore = create<AuthState>((set) => ({
  userId: restoredSession?.userId ?? null,
  displayName: restoredSession?.displayName ?? null,
  role: restoredSession?.role ?? null,
  isCoach: restoredSession?.isCoach ?? false,
  avatarUrl: restoredSession?.avatarUrl ?? null,
  inGameNickname: null,
  isAuthenticated: restoredSession !== null,
  sessionExpired: false,
  loginWithToken: (token) => {
    const session = decodeSessionFromToken(token)

    if (!session) {
      return false
    }

    localStorage.removeItem(SESSION_EXPIRED_KEY)
    localStorage.setItem(STORAGE_KEYS.accessToken, token)
    set((state) => ({
      userId: session.userId,
      displayName: session.displayName,
      role: session.role,
      isCoach: session.isCoach,
      avatarUrl: session.avatarUrl,
      // A token refresh (SessionRefresh runs this on every focus/visibility change) re-decodes the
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
    localStorage.removeItem(STORAGE_KEYS.accessToken)
    set(signedOut)
  },
  expireSession: () => {
    // Written before the token is removed, so other tabs can tell why it disappeared.
    localStorage.setItem(SESSION_EXPIRED_KEY, '1')
    localStorage.removeItem(STORAGE_KEYS.accessToken)
    set({ ...signedOut, sessionExpired: true })
  },
}))

// Signing in, out or renewing in one tab applies to the others. `key` is null when storage is cleared as a whole.
window.addEventListener('storage', (event) => {
  if (event.key !== null && event.key !== STORAGE_KEYS.accessToken) return

  const token = localStorage.getItem(STORAGE_KEYS.accessToken)
  if (!token || !useAuthStore.getState().loginWithToken(token)) {
    useAuthStore.setState({
      ...signedOut,
      sessionExpired: localStorage.getItem(SESSION_EXPIRED_KEY) !== null,
    })
  }
})
