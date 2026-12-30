import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { RosterBoard } from './RosterBoard'

const member = {
  id: 'u1',
  displayName: 'Zenek',
  role: 'Player',
  isCoach: false,
  avatarUrl: null,
  teamRole: null,
  rosterSlot: null,
  pinColor: null,
  pinMark: null,
  inGameNickname: null,
  steamId64: null,
  steamLinkedAtUtc: null,
  secondaryTeamRoles: [],
  showInStats: true,
  showInCalendar: true,
  faceitNickname: null,
}

describe('RosterBoard', () => {
  it('shows only the main five and the bench, with legacy and empty slots on the bench', async () => {
    mockFetch([member, { ...member, id: 'u2', displayName: 'Stary', rosterSlot: 'StandIn' }])
    renderWithProviders(<RosterBoard />)

    await screen.findByText('Zenek')
    const bench = screen.getByRole('heading', { name: 'Ławka' }).parentElement!
    expect(bench).toHaveTextContent('Zenek')
    expect(bench).toHaveTextContent('Stary')
    expect(screen.queryByText('Pozostali')).not.toBeInTheDocument()
    expect(screen.queryByText(/stand-in/i)).not.toBeInTheDocument()
  })

  it('keeps a coach who does not play off the bench but still lets them join the five', async () => {
    mockFetch([member, { ...member, id: 'u2', displayName: 'Kuba', isCoach: true }])
    renderWithProviders(<RosterBoard />)

    const coaches = (await screen.findByRole('heading', { name: 'Trener (nie gra w meczach)' }))
      .parentElement!
    expect(coaches).toHaveTextContent('Kuba')
    expect(screen.getByRole('heading', { name: 'Ławka' }).parentElement).not.toHaveTextContent('Kuba')

    await userEvent.click(screen.getByRole('button', { name: 'Przenieś: Kuba' }))

    expect(screen.getByRole('menuitem', { name: 'Przenieś do głównego składu' })).toBeInTheDocument()
    expect(screen.queryByRole('menuitem', { name: 'Przenieś na ławkę' })).not.toBeInTheDocument()
  })
})
