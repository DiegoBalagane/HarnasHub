import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { UsersTab } from './UsersTab'

const member = {
  id: 'u1',
  displayName: 'Zenek',
  role: 'Player',
  isCoach: false,
  avatarUrl: null,
  teamRole: null,
  rosterSlot: 'Main',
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

describe('UsersTab', () => {
  it("opens a person's settings in a sheet", async () => {
    mockFetch([member])
    renderWithProviders(<UsersTab />)

    await userEvent.click(await screen.findByRole('button', { name: /Zenek/ }))

    const sheet = screen.getByRole('dialog', { hidden: true })
    expect(within(sheet).getByRole('checkbox', { name: 'Główny skład' })).toBeChecked()
  })
})
