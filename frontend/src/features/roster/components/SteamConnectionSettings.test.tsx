import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it } from 'vitest'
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
})
