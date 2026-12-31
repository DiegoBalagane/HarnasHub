import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { IntegrationsTab } from './IntegrationsTab'

const status = {
  faceitApiKeyConfigured: true,
  faceitDownloadsTokenConfigured: false,
  s3Configured: true,
  discordWebhookConfigured: true,
  frontendBaseUrlConfigured: true,
  discordChannels: { announcements: true, matchSchedule: false, demoReview: true, opponentScouting: false },
}

describe('IntegrationsTab', () => {
  it('lists the four Discord channels with their status and env var names', async () => {
    mockFetch(status)
    renderWithProviders(<IntegrationsTab />)

    const card = (await screen.findByRole('heading', { name: 'Discord' })).closest('li') as HTMLElement
    const channel = (name: string) => within(card).getByRole('heading', { name }).closest('li') as HTMLElement

    expect(within(channel('Ogłoszenia')).getByText('Włączone')).toBeInTheDocument()
    expect(within(channel('Terminarz meczów')).getByText('Nieskonfigurowane')).toBeInTheDocument()
    expect(within(channel('Analiza demek')).getByText('Włączone')).toBeInTheDocument()
    expect(
      within(channel('Scouting rywali')).getByText(/Discord__Webhooks__OpponentScouting/),
    ).toBeInTheDocument()
    expect(
      within(channel('Terminarz meczów')).getByText(/Discord__Webhooks__MatchSchedule/),
    ).toBeInTheDocument()
  })

  it('says why the recording bot does not work', async () => {
    const problem = 'Bot nie jest na serwerze Discord drużyny.'
    mockFetch({
      ...status,
      voiceRecording: { isConfigured: true, isConnected: false, problem, lastRecording: null },
    })
    renderWithProviders(<IntegrationsTab />)

    expect(await screen.findByText(problem)).toBeInTheDocument()
    expect(screen.getByText('Nie działa')).toBeInTheDocument()
    expect(screen.queryByText(/Ostatnie nagranie/)).not.toBeInTheDocument()
  })

  it('judges the last recording', async () => {
    mockFetch({
      ...status,
      voiceRecording: {
        isConfigured: true,
        isConnected: true,
        problem: null,
        lastRecording: {
          startedAtUtc: '2026-12-30T18:00:00Z',
          endedAtUtc: '2026-12-30T20:00:00Z',
          status: 'Ready',
          endReason: 'Manual',
          people: 5,
          packets: 1000,
          lostPackets: 80,
          hasQualityIssues: true,
        },
      },
    })
    renderWithProviders(<IntegrationsTab />)

    expect(await screen.findByText('Są braki w dźwięku.')).toBeInTheDocument()
    expect(screen.getByText(/Nagrane osoby: 5\. Zgubiony dźwięk: 8/)).toBeInTheDocument()
  })
})
