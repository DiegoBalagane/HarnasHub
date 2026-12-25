import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { apiClient } from './apiClient'

const session = { userId: 'u1', displayName: 'Ann', role: 'Player', isCoach: false, avatarUrl: null }
const reply = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })

describe('apiClient after a 401', () => {
  beforeEach(() => {
    useAuthStore.getState().startSession(session)
  })

  it('renews the session once and repeats the request', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(reply({}, 401))
      .mockResolvedValueOnce(reply(session))
      .mockResolvedValueOnce(reply({ ok: true }))
    vi.stubGlobal('fetch', fetchMock)

    await expect(apiClient.get('/api/x')).resolves.toEqual({ ok: true })

    expect(fetchMock.mock.calls.map(([url]) => url)).toEqual(['/api/x', '/api/auth/refresh', '/api/x'])
  })

  it('ends the session when the renewal is refused too', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation(() => Promise.resolve(reply({}, 401))),
    )

    await expect(apiClient.get('/api/x')).rejects.toMatchObject({ status: 401 })

    expect(useAuthStore.getState().sessionExpired).toBe(true)
  })
})
