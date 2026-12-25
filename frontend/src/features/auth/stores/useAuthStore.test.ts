import { beforeEach, describe, expect, it } from 'vitest'
import { STORAGE_KEYS } from '../../../constants'
import { useAuthStore } from './useAuthStore'

function session(userId: string) {
  return { userId, displayName: 'Ann', role: 'Player', isCoach: true, avatarUrl: null }
}

describe('useAuthStore', () => {
  beforeEach(() => useAuthStore.getState().clearSession())

  it('rejects a session without an account without touching the session', () => {
    expect(useAuthStore.getState().startSession(session(''))).toBe(false)
    expect(useAuthStore.getState().isAuthenticated).toBe(false)
  })

  it('stores the profile, never a token, on login', () => {
    expect(useAuthStore.getState().startSession(session('u1'))).toBe(true)
    const state = useAuthStore.getState()
    expect(state).toMatchObject({
      userId: 'u1',
      displayName: 'Ann',
      role: 'Player',
      isCoach: true,
      isAuthenticated: true,
    })
    expect(localStorage.getItem(STORAGE_KEYS.session)).toBeTruthy()
    expect(localStorage.getItem(STORAGE_KEYS.accessToken)).toBeNull()
  })

  it('keeps the nickname on a refresh of the same account but resets it for another one', () => {
    useAuthStore.getState().startSession(session('u1'))
    useAuthStore.getState().setInGameNickname('ann')
    useAuthStore.getState().startSession(session('u1'))
    expect(useAuthStore.getState().inGameNickname).toBe('ann')
    useAuthStore.getState().startSession(session('u2'))
    expect(useAuthStore.getState().inGameNickname).toBeNull()
  })

  it('clears the whole session and the stored profile on logout', () => {
    useAuthStore.getState().startSession(session('u1'))
    useAuthStore.getState().clearSession()
    expect(useAuthStore.getState().isAuthenticated).toBe(false)
    expect(localStorage.getItem(STORAGE_KEYS.session)).toBeNull()
  })
})
