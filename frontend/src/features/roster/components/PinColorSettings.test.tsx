import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { PinColorSettings } from './PinColorSettings'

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

describe('PinColorSettings', () => {
  afterEach(() => useAuthStore.setState({ userId: null }))

  it('lets a bench member pick a colour', async () => {
    useAuthStore.setState({ userId: 'u1' })
    mockFetch([member])
    renderWithProviders(<PinColorSettings />)

    expect(await screen.findByRole('button', { name: 'Niebieski' })).toBeEnabled()
  })
})
