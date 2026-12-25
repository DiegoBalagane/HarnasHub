import { beforeEach, describe, expect, it } from 'vitest'
import { STORAGE_KEYS } from '../constants'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { mockFetch } from '../test/renderWithProviders'
import { renewSession } from './sessionRenewal'

const session = { userId: 'u1', displayName: 'Ann', role: 'Player', isCoach: false, avatarUrl: null }

describe('renewSession', () => {
  beforeEach(() => useAuthStore.setState({ isAuthenticated: false, sessionExpired: false, userId: null }))

  it('exchanges a token of an older version for the cookie and forgets it', async () => {
    localStorage.setItem(STORAGE_KEYS.accessToken, 'old')
    const fetchMock = mockFetch(session)

    await expect(renewSession()).resolves.toBe('renewed')

    const init = fetchMock.mock.calls[0][1] as RequestInit
    expect(init.credentials).toBe('include')
    expect((init.headers as Record<string, string>).Authorization).toBe('Bearer old')
    expect(localStorage.getItem(STORAGE_KEYS.accessToken)).toBeNull()
    expect(localStorage.getItem(STORAGE_KEYS.session)).toContain('u1')
  })

  it('ends a session only on 401', async () => {
    useAuthStore.getState().startSession(session)

    mockFetch({}, 500)
    await expect(renewSession()).resolves.toBe('unavailable')
    expect(useAuthStore.getState().isAuthenticated).toBe(true)

    mockFetch({}, 401)
    await expect(renewSession()).resolves.toBe('expired')
    expect(useAuthStore.getState().sessionExpired).toBe(true)
    expect(localStorage.getItem(STORAGE_KEYS.session)).toBeNull()
  })

  it('does not call a failed first sign-in an expired session', async () => {
    mockFetch({}, 401)

    await expect(renewSession()).resolves.toBe('expired')

    expect(useAuthStore.getState().sessionExpired).toBe(false)
  })
})
