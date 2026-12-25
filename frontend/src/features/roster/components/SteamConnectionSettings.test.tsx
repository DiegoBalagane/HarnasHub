import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { SteamConnectionSettings } from './SteamConnectionSettings'

const manual = { id: 'u1', steamId64: '76561198000000001', steamLinkedAtUtc: null }

describe('SteamConnectionSettings', () => {
  beforeEach(() => {
    useAuthStore.setState({ userId: 'u1', isAuthenticated: true })
  })

  it('never shows the account number', async () => {
    mockFetch([manual])
    renderWithProviders(<SteamConnectionSettings />)

    expect(await screen.findByText('Połączono ręcznie, niepotwierdzone przez Steam')).toBeInTheDocument()
    expect(screen.queryByText(/7656119/)).not.toBeInTheDocument()
  })

  it('tells the server the manual account was theirs only when the box is ticked', async () => {
    const fetchMock = mockFetch([manual])
    const user = userEvent.setup()
    renderWithProviders(<SteamConnectionSettings />)

    await user.click(await screen.findByRole('button', { name: 'Odłącz' }))
    await user.click(screen.getByRole('checkbox'))
    const confirm = screen.getAllByRole('button', { name: 'Odłącz' }).at(-1)!
    await user.click(confirm)

    await waitFor(() =>
      expect(fetchMock.mock.calls.map(([url]) => String(url))).toContain(
        '/api/roster/me/steam-id?previousBelongedToMember=true',
      ),
    )
  })

  it('shows a confirmed account with its date and profile link', async () => {
    mockFetch([{ ...manual, steamLinkedAtUtc: '2026-12-01T10:00:00Z' }])
    renderWithProviders(<SteamConnectionSettings />)

    expect(await screen.findByText(/Połączono · /)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Zmień konto' })).toBeEnabled()
    expect(screen.getByRole('link', { name: 'Zobacz profil Steam' })).toHaveAttribute(
      'href',
      'https://steamcommunity.com/profiles/76561198000000001',
    )
  })

  it('starts linking and unlocks the button again after a failure', async () => {
    const fetchMock = vi.fn(async (input: string | URL | Request) =>
      String(input).includes('/steam/link/start')
        ? new Response(JSON.stringify({ title: 'x', detail: 'Steam nie działa.' }), { status: 500 })
        : new Response(JSON.stringify([{ id: 'u1', steamId64: null, steamLinkedAtUtc: null }])),
    )
    vi.stubGlobal('fetch', fetchMock)
    renderWithProviders(<SteamConnectionSettings />)

    await userEvent.click(await screen.findByRole('button', { name: 'Połącz ze Steam' }))

    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Połącz ze Steam' })).toBeEnabled()
  })
})
