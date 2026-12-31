import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'
import type { VoiceRecording, VoiceStatus } from '../../../services/voiceApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { MatchRecordings } from './MatchRecordings'
import { MyRecordingsSettings } from './MyRecordingsSettings'
import { RecordingList } from './RecordingList'
import { VoiceControls } from './VoiceControls'

const status = (changes: Partial<VoiceStatus> = {}): VoiceStatus => ({
  isConfigured: true,
  isConnected: true,
  problem: null,
  recording: null,
  channels: [
    { id: 'c1', name: 'Lobby', membersOnChannel: 1 },
    { id: 'c2', name: 'Mecz', membersOnChannel: 5 },
  ],
  hasRecordings: false,
  ...changes,
})

const recording = (changes: Partial<VoiceRecording> = {}): VoiceRecording => ({
  id: 'r1',
  channelName: 'Mecz',
  startedAtUtc: '2026-12-30T19:00:00Z',
  endedAtUtc: '2026-12-30T20:00:00Z',
  status: 'Ready',
  opponent: 'Rywale',
  keepForever: false,
  expiresAtUtc: null,
  hasQualityIssues: false,
  linkedMatchIds: [],
  people: ['Ala', 'Olek'],
  ...changes,
})

const as = (role: 'Player' | 'Manager') => useAuthStore.setState({ role, isCoach: false })

describe('voice recording screens', () => {
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false }))

  it('shows nothing of the recorder while no bot is set up', async () => {
    as('Manager')
    const fetchMock = stubRoutes({ '/api/voice/status': status({ isConfigured: false }) })
    const { container } = renderWithProviders(
      <>
        <VoiceControls />
        <MyRecordingsSettings />
      </>,
    )

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(container).toBeEmptyDOMElement()
  })

  it('tells a player how to start and gives them no buttons', async () => {
    as('Player')
    stubRoutes({ '/api/voice/status': status() })
    renderWithProviders(<VoiceControls />)

    expect(await screen.findByText(/startharnas/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Nagrywaj' })).not.toBeInTheDocument()
  })

  it('lets the staff record the fullest channel', async () => {
    as('Manager')
    const fetchMock = stubRoutes({ '/api/voice/status': status(), '/api/voice/recordings': { id: 'r2' } })
    renderWithProviders(<VoiceControls />)

    await userEvent.click(await screen.findByRole('button', { name: 'Nagrywaj' }))

    expect(writes(fetchMock)[0]).toMatchObject({ method: 'POST', body: { channelId: 'c2' } })
  })

  it('says a match has no recording yet', async () => {
    as('Player')
    stubRoutes({ '/api/voice/status': status(), '/api/voice/recordings': [] })
    renderWithProviders(<MatchRecordings matchResultId="m1" />)

    expect(await screen.findByText('Do tego meczu nie ma nagrania.')).toBeInTheDocument()
  })

  it('lets a player listen but not keep, pin or delete a recording', () => {
    as('Player')
    stubRoutes({})
    renderWithProviders(<RecordingList recordings={[recording()]} />)

    expect(screen.getByRole('button', { name: 'Odsłuchaj' })).toBeInTheDocument()
    for (const name of ['Zachowaj', 'Przypnij do meczu', 'Usuń']) {
      expect(screen.queryByRole('button', { name })).not.toBeInTheDocument()
    }
  })

  it('offers the staff no player and no delete while the recording runs', () => {
    as('Manager')
    stubRoutes({})
    renderWithProviders(<RecordingList recordings={[recording({ status: 'Recording' })]} />)

    expect(screen.getByText('Trwa nagrywanie')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Odsłuchaj' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Usuń' })).not.toBeInTheDocument()
  })

  it('removes my own voice only after a confirmation', async () => {
    as('Player')
    const fetchMock = stubRoutes({
      '/api/voice/status': status({ isConfigured: false, hasRecordings: true }),
      '/api/voice/my-tracks': { deleted: 2 },
    })
    renderWithProviders(<MyRecordingsSettings />)

    await userEvent.click(await screen.findByRole('button', { name: 'Usuń moje nagrania' }))
    expect(writes(fetchMock)).toHaveLength(0)
    await userEvent.click(screen.getByRole('button', { name: 'Usuń', hidden: true }))

    expect(writes(fetchMock)[0]).toMatchObject({
      method: 'DELETE',
      url: expect.stringContaining('my-tracks'),
    })
  })
})
