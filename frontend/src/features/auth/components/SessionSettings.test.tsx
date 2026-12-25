import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { STORAGE_KEYS } from '../../../constants'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../stores/useAuthStore'
import { SessionSettings } from './SessionSettings'

function stubFetch(status: number) {
  const fetchMock = vi.fn(
    async (_input: string | URL | Request, _init?: RequestInit) =>
      new Response(status === 204 ? null : JSON.stringify({ detail: 'Nie udało się.' }), { status }),
  )
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

async function confirmSignOut() {
  await userEvent.click(screen.getByRole('button', { name: 'Wyloguj wszędzie' }))
  const dialog = screen.getByRole('alertdialog')
  await userEvent.click(within(dialog).getByRole('button', { name: 'Wyloguj wszędzie' }))
}

describe('SessionSettings', () => {
  beforeEach(() => {
    useAuthStore.getState().startSession({
      userId: 'u1',
      displayName: 'Zenek',
      role: 'Player',
      isCoach: false,
      avatarUrl: null,
    })
  })

  it('asks first, then ends every session and signs out here', async () => {
    const fetchMock = stubFetch(204)
    renderWithProviders(<SessionSettings />)

    await userEvent.click(screen.getByRole('button', { name: 'Wyloguj wszędzie' }))
    expect(fetchMock).not.toHaveBeenCalled()
    await userEvent.click(
      within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Wyloguj wszędzie' }),
    )

    await waitFor(() => expect(useAuthStore.getState().isAuthenticated).toBe(false))
    expect(String(fetchMock.mock.calls[0][0])).toContain('/api/auth/logout-all')
    expect(localStorage.getItem(STORAGE_KEYS.session)).toBeNull()
  })

  it('stays signed in and says why when the server refuses', async () => {
    stubFetch(500)
    renderWithProviders(<SessionSettings />)

    await confirmSignOut()

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się.')
    expect(useAuthStore.getState().isAuthenticated).toBe(true)
  })
})
