import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { AddIncidentForm } from './AddIncidentForm'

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

describe('AddIncidentForm', () => {
  it('offers players only, not the coach or a guest', async () => {
    mockFetch([
      member,
      { ...member, id: 'u2', displayName: 'Trener', isCoach: true },
      { ...member, id: 'u3', displayName: 'Nowy', role: 'Guest' },
    ])
    renderWithProviders(<AddIncidentForm />)

    expect(await screen.findByRole('option', { name: 'Zenek' })).toBeInTheDocument()
    expect(screen.queryByRole('option', { name: 'Trener' })).not.toBeInTheDocument()
    expect(screen.queryByRole('option', { name: 'Nowy' })).not.toBeInTheDocument()
  })
})
