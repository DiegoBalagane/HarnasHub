import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import type { TeamMember } from '../../../services/rosterApi'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { SteamIdField } from './SteamIdField'

const member = {
  id: 'u2',
  displayName: 'Zenek',
  inGameNickname: null,
  steamId64: '76561198000000001',
  steamLinkedAtUtc: '2026-12-01T10:00:00Z',
} as TeamMember

async function changeNumber() {
  const input = screen.getByLabelText('SteamID64 lub link do profilu')
  await userEvent.clear(input)
  await userEvent.type(input, '76561198012345678')
  await userEvent.click(screen.getByRole('button', { name: 'Zapisz SteamID' }))
}

describe('SteamIdField', () => {
  it('says where the number came from', () => {
    renderWithProviders(<SteamIdField member={member} />)

    expect(screen.getByText('Potwierdzone przez Steam')).toBeInTheDocument()
  })

  it('asks before overwriting a confirmed account and saves only after that', async () => {
    const fetchMock = mockFetch(member)
    renderWithProviders(<SteamIdField member={member} />)

    await changeNumber()
    expect(screen.getByRole('alertdialog')).toHaveTextContent('Zmiana zdejmie to potwierdzenie')
    expect(fetchMock).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Nadpisz' }))

    await waitFor(() => expect(fetchMock.mock.calls[0]?.[1]?.method).toBe('PATCH'))
  })

  it('shows who holds a taken number', async () => {
    mockFetch({ title: 'x', detail: 'To konto Steam ma już Kuba.' }, 409)
    renderWithProviders(<SteamIdField member={{ ...member, steamId64: null, steamLinkedAtUtc: null }} />)

    await changeNumber()

    expect(await screen.findByRole('alert')).toHaveTextContent('ma już Kuba')
  })
})
