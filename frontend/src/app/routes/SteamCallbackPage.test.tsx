import { screen, waitFor } from '@testing-library/react'
import { StrictMode } from 'react'
import { Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { mockFetch, renderWithProviders } from '../../test/renderWithProviders'
import { SteamCallbackPage } from './SteamCallbackPage'

const response = '#state=s1&openid.mode=id_res&openid.sig=abc'

function open(hash: string) {
  window.history.replaceState(null, '', `/settings/steam${hash}`)
  return renderWithProviders(
    <StrictMode>
      <Routes>
        <Route path="/settings/steam" element={<SteamCallbackPage />} />
        <Route path="/settings" element={<p>ustawienia</p>} />
      </Routes>
    </StrictMode>,
    { route: '/settings/steam' },
  )
}

describe('SteamCallbackPage', () => {
  beforeEach(() => {
    useAuthStore.setState({ userId: 'u1', isAuthenticated: true, role: 'Player' })
  })

  afterEach(() => window.history.replaceState(null, '', '/'))

  it('sends the response once, even under StrictMode, and drops it from the address', async () => {
    const fetchMock = mockFetch({ id: 'u1' })

    open(response)

    expect(await screen.findByText('ustawienia')).toBeInTheDocument()
    expect(window.location.hash).toBe('')
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(String(fetchMock.mock.calls[0][0])).toContain('/api/steam/link/complete')
    expect(JSON.parse(String(fetchMock.mock.calls[0][1]?.body))).toEqual({
      state: 's1',
      parameters: { 'openid.mode': 'id_res', 'openid.sig': 'abc' },
    })
  })

  it.each([
    ['#openid.mode=cancel&state=s1', 'Anulowano'],
    ['#error=invalid', 'Zacznij od nowa'],
    ['', 'Zacznij od nowa'],
  ])('explains %s without calling the server', async (hash, text) => {
    const fetchMock = mockFetch({})

    open(hash)

    expect(await screen.findByRole('alert')).toHaveTextContent(text)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('tells a browser without a session where to go and sends nothing', async () => {
    useAuthStore.setState({ userId: null, isAuthenticated: false, role: null })
    const fetchMock = mockFetch({})

    open(response)

    expect(screen.getByRole('alert')).toHaveTextContent('nie jest zalogowana')
    expect(screen.getByRole('link', { name: 'Zaloguj się' })).toHaveAttribute('href', '/login')
    await waitFor(() => expect(window.location.hash).toBe(''))
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each([
    [400, 'Sesja łączenia wygasła.'],
    [409, 'To konto Steam ma już Zenek.'],
  ])('shows what the server said with status %i', async (status, detail) => {
    mockFetch({ title: 'x', detail }, status)

    open(response)

    expect(await screen.findByRole('alert')).toHaveTextContent(detail)
    expect(screen.getByRole('link', { name: 'Wróć do ustawień' })).toBeInTheDocument()
  })
})
