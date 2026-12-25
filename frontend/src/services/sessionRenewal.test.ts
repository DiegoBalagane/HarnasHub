import { beforeEach, describe, expect, it, vi } from 'vitest'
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

  it.each([
    ['an older token', () => localStorage.setItem(STORAGE_KEYS.accessToken, 'old')],
    ['a cookie session', () => void useAuthStore.getState().startSession(session)],
  ])('stays signed out when signing out during a renewal with %s', async (_, signIn) => {
    signIn()
    let answer: (response: Response) => void = () => {}
    const fetchMock = vi
      .fn()
      .mockImplementation((url: string) =>
        url.endsWith('/refresh')
          ? new Promise<Response>((resolve) => (answer = resolve))
          : Promise.resolve(new Response(null, { status: 204 })),
      )
    vi.stubGlobal('fetch', fetchMock)

    const renewal = renewSession()
    useAuthStore.getState().clearSession()
    answer(new Response(JSON.stringify(session)))

    await expect(renewal).resolves.toBe('expired')
    expect(localStorage.getItem(STORAGE_KEYS.session)).toBeNull()
    // The second logout removes the cookie the late answer set.
    expect(fetchMock.mock.calls.filter(([url]) => String(url).endsWith('/logout'))).toHaveLength(2)
  })
})
