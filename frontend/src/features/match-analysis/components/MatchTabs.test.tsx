import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import type { MatchTab } from '../matchUrl'
import { MatchTabs } from './MatchTabs'

let allowed = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => allowed }))
vi.mock('./MatchInsightsPanel', () => ({ MatchInsightsPanel: () => <p>boczne wnioski</p> }))
vi.mock('./MatchSummaryPanel', () => ({ MatchSummaryPanel: () => <p>podsumowanie</p> }))
vi.mock('./PlayerTrendsPanel', () => ({ PlayerTrendsPanel: () => <p>gracze</p> }))
vi.mock('./MatchDeepAnalysisPanel', () => ({ MatchDeepAnalysisPanel: () => <p>analiza</p> }))
vi.mock('./KeyMomentsPanel', () => ({ KeyMomentsPanel: () => <p>momenty</p> }))

const render = (tab: MatchTab) =>
  renderWithProviders(
    <MatchTabs
      matchResultId="m1"
      tab={tab}
      onTabChange={() => {}}
      round={null}
      onRoundChange={() => {}}
      players={null}
    />,
  )

describe('MatchTabs', () => {
  beforeEach(() => {
    allowed = true
    mockFetch({ ourTeamResolved: true, rounds: [] })
  })

  it('shows the summary without the side insights on the report tab', () => {
    render('ai')

    expect(screen.getByText('podsumowanie')).toBeInTheDocument()
    expect(screen.getByText('gracze')).toBeInTheDocument()
    expect(screen.queryByText('boczne wnioski')).toBeNull()
  })

  it('keeps the side insights beside the overview', () => {
    render('overview')

    expect(screen.getByText('boczne wnioski')).toBeInTheDocument()
    expect(screen.queryByText('podsumowanie')).toBeNull()
  })

  it('shows an unreadable timeline once, without retries or side insights', async () => {
    const fetchMock = mockFetch({ detail: 'Brak pliku osi czasu.' }, 400)
    render('overview')

    expect(await screen.findByText('Brak pliku osi czasu.')).toBeInTheDocument()
    expect(screen.queryByText('boczne wnioski')).toBeNull()
    const timelineCalls = fetchMock.mock.calls.filter(([url]) => String(url).endsWith('/timeline'))
    expect(timelineCalls).toHaveLength(1)
  })

  it('puts the key moments in the report for a coach', () => {
    render('ai')

    expect(screen.getByText('momenty')).toBeInTheDocument()
  })

  it('puts the key moments on the overview for a player', () => {
    allowed = false

    render('overview')

    expect(screen.getByText('momenty')).toBeInTheDocument()
  })

  it('has no recordings tab without a bot or a recording', () => {
    render('voice')

    expect(screen.queryByRole('tab', { name: 'Nagrania' })).toBeNull()
    expect(screen.getByText('analiza')).toBeInTheDocument()
  })

  it('shows the recordings tab once the bot is set up', async () => {
    mockFetch({ isConfigured: true, channels: [], recording: null, ourTeamResolved: true, rounds: [] })

    render('overview')

    expect(await screen.findByRole('tab', { name: 'Nagrania' })).toBeInTheDocument()
  })

  it('gives players no report tab', () => {
    allowed = false

    render('ai')

    expect(screen.queryByRole('tab', { name: 'Raport trenera' })).toBeNull()
    expect(screen.queryByText('podsumowanie')).toBeNull()
    expect(screen.getByText('analiza')).toBeInTheDocument()
  })
})
