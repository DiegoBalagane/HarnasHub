import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { VoiceRecordingDetails, VoiceTrack } from '../../../services/voiceApi'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { VoicePlayer } from './VoicePlayer'

let isStaff = false
let playsOgg = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => isStaff }))
vi.mock('../canPlayOgg', () => ({ canPlayOgg: () => playsOgg }))

const track = (id: string, name: string, extra: Partial<VoiceTrack> = {}): VoiceTrack => ({
  id,
  speakerId: `s-${id}`,
  name,
  discordName: name,
  userId: null,
  isUnknown: false,
  hasOwnChoice: false,
  hasSpeakerChoice: false,
  isMine: false,
  url: `https://example.com/${id}.ogg`,
  urlExpiresAtUtc: null,
  durationMs: 60_000,
  speech: [1000, 2000],
  ...extra,
})

const details: VoiceRecordingDetails = {
  recording: {
    id: 'r1',
    channelName: 'Mecz',
    startedAtUtc: '2026-12-30T19:00:00Z',
    endedAtUtc: '2026-12-30T19:01:00Z',
    status: 'Ready',
    opponent: null,
    keepForever: false,
    expiresAtUtc: null,
    hasQualityIssues: false,
    linkedMatchIds: [],
    people: ['Ala', 'gość'],
  },
  gaps: [],
  tracks: [track('1', 'Ala', { isMine: true }), track('2', 'gość', { isUnknown: true })],
}

const render = () =>
  renderWithProviders(<VoicePlayer details={details} refreshUrls={async () => details.tracks} />)

describe('VoicePlayer', () => {
  beforeEach(() => {
    isStaff = false
    playsOgg = true
    mockFetch([])
  })

  it('lets a player remove only their own voice and name nobody', () => {
    render()

    expect(screen.getByRole('button', { name: 'Usuń głos: Ala' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Usuń głos: gość' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Kto to jest?' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Zmień osobę' })).toBeNull()
  })

  it('offers the staff a name for every voice, remembered by default', async () => {
    isStaff = true
    render()

    expect(screen.getByRole('button', { name: 'Zmień osobę' })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Kto to jest?' }))

    expect(screen.getByRole('checkbox', { name: 'Zapamiętaj też na inne nagrania' })).toBeChecked()
  })

  it('mutes and solos a person', async () => {
    render()

    await userEvent.click(screen.getByRole('button', { name: 'Wycisz: Ala' }))
    await userEvent.click(screen.getByRole('button', { name: 'Solo: gość' }))

    expect(screen.getByRole('button', { name: 'Wycisz: Ala' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('button', { name: 'Solo: gość' })).toHaveAttribute('aria-pressed', 'true')
  })

  it('tells an old iPhone to update instead of showing a dead button', () => {
    playsOgg = false
    render()

    expect(screen.getByText('Zaktualizuj iOS, żeby odsłuchać.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Odtwórz' })).toBeNull()
  })
})
