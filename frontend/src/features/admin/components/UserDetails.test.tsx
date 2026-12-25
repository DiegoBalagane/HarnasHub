import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { TeamMember } from '../../../services/rosterApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { UserDetails } from './UserDetails'

const member: TeamMember = {
  id: '11111111-1111-1111-1111-111111111111',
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

function stubFetch() {
  const fetchMock = vi.fn(
    async (_input: string | URL | Request, _init?: RequestInit) =>
      new Response(JSON.stringify(member), { status: 200 }),
  )
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function lastPatch(fetchMock: ReturnType<typeof stubFetch>) {
  return fetchMock.mock.calls.find(([, init]) => init?.method === 'PATCH')
}

describe('UserDetails visibility, FACEIT nickname and SteamID', () => {
  it('saves the stats toggle at once, keeping the calendar flag', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(<UserDetails member={member} isSelf={false} onDelete={() => undefined} />)

    await userEvent.click(screen.getByRole('switch', { name: 'Widoczny w statystykach' }))

    await waitFor(() => {
      const patch = lastPatch(fetchMock)
      expect(String(patch?.[0])).toContain(`/api/roster/${member.id}/visibility`)
      expect(patch?.[1]?.body).toBe(JSON.stringify({ showInStats: false, showInCalendar: true }))
    })
  })

  it('saves the calendar toggle keeping the stats flag and shows hidden state', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(
      <UserDetails member={{ ...member, showInStats: false }} isSelf={false} onDelete={() => undefined} />,
    )

    expect(screen.getByRole('switch', { name: 'Widoczny w statystykach' })).not.toBeChecked()
    await userEvent.click(screen.getByRole('switch', { name: 'Widoczny w kalendarzu' }))

    await waitFor(() => {
      expect(lastPatch(fetchMock)?.[1]?.body).toBe(
        JSON.stringify({ showInStats: false, showInCalendar: false }),
      )
    })
  })

  it('saves a trimmed FACEIT nickname through the dedicated endpoint', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(<UserDetails member={member} isSelf={false} onDelete={() => undefined} />)
    const save = screen.getByRole('button', { name: 'Zapisz nick' })

    expect(save).toBeDisabled()
    await userEvent.type(screen.getByLabelText('Nick FACEIT'), '  s1mple ')
    await userEvent.click(save)

    await waitFor(() => {
      const patch = lastPatch(fetchMock)
      expect(String(patch?.[0])).toContain(`/api/roster/${member.id}/faceit-nickname`)
      expect(patch?.[1]?.body).toBe(JSON.stringify({ nickname: 's1mple' }))
    })
  })

  it('rejects a blank nickname and clears a saved one with null', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(
      <UserDetails member={{ ...member, faceitNickname: 'old' }} isSelf={false} onDelete={() => undefined} />,
    )
    const input = screen.getByLabelText('Nick FACEIT')

    await userEvent.type(input, '   ')
    await userEvent.clear(input)
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz nick' }))

    await waitFor(() => {
      expect(lastPatch(fetchMock)?.[1]?.body).toBe(JSON.stringify({ nickname: null }))
    })
  })

  it('flags a whitespace-only draft as invalid and disables saving', async () => {
    stubFetch()
    renderWithProviders(<UserDetails member={member} isSelf={false} onDelete={() => undefined} />)

    await userEvent.type(screen.getByLabelText('Nick FACEIT'), '   ')

    expect(screen.getByText('Nick nie może być pusty')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Zapisz nick' })).toBeDisabled()
  })

  it('saves the number taken from a pasted profile link', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(<UserDetails member={member} isSelf={false} onDelete={() => undefined} />)

    await userEvent.click(screen.getByLabelText('SteamID64 lub link do profilu'))
    await userEvent.paste('https://steamcommunity.com/profiles/76561198012345678')
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz SteamID' }))

    await waitFor(() => {
      expect(lastPatch(fetchMock)?.[1]?.body).toContain('76561198012345678')
    })
  })

  it('shows the coach tag as off and locked for a guest, whatever the stored value says', () => {
    stubFetch()
    renderWithProviders(
      <UserDetails
        member={{ ...member, role: 'Guest', isCoach: true }}
        isSelf={false}
        onDelete={() => undefined}
      />,
    )

    const coach = screen.getByRole('checkbox', { name: /trener/i })
    expect(coach).not.toBeChecked()
    expect(coach).toBeDisabled()
  })

  it('moves a player out of the main five by unticking it', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(<UserDetails member={member} isSelf={false} onDelete={() => undefined} />)

    await userEvent.click(screen.getByRole('checkbox', { name: 'Główny skład' }))

    await waitFor(() => {
      const patch = lastPatch(fetchMock)
      expect(String(patch?.[0])).toContain(`/api/roster/${member.id}/roster-slot`)
      expect(patch?.[1]?.body).toBe(JSON.stringify({ rosterSlot: null }))
    })
  })

  it('explains that a custom-URL link has no number', async () => {
    stubFetch()
    renderWithProviders(<UserDetails member={member} isSelf={false} onDelete={() => undefined} />)

    await userEvent.click(screen.getByLabelText('SteamID64 lub link do profilu'))
    await userEvent.paste('https://steamcommunity.com/id/zenek')

    expect(screen.getByRole('alert')).toHaveTextContent('nie zawiera numeru')
    expect(screen.getByRole('button', { name: 'Zapisz SteamID' })).toBeDisabled()
  })
})
