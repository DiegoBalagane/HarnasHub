import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import type { MapAnalytics, ProTeamComparison } from '../../../services/matchAnalysisApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { MapStatsTab } from './MapStatsTab'

const rate = { won: 3, total: 10 }

const comparison: ProTeamComparison = {
  code: 'retake-ct',
  title: "Retake'i",
  side: 'CT',
  unit: 'Share',
  verdict: 'Worse',
  ourText: '1 z 10 (10%)',
  proText: '30%',
  action: 'Ćwiczcie retake 3v3.',
  ourValue: 0.1,
  proValue: 0.3,
  proLow: null,
  proHigh: null,
  proDemos: 12,
  allMaps: false,
  smallSample: false,
  rounds: [],
}

const analytics = (changes: Partial<MapAnalytics> = {}): MapAnalytics => ({
  map: 'Mirage',
  hasZones: false,
  matchesAnalyzed: 2,
  matchesSkipped: 0,
  roundsAnalyzed: 44,
  tSide: rate,
  ctSide: rate,
  pistol: rate,
  buyTypes: [],
  tSites: [],
  ctRetakes: [],
  openings: [],
  trades: { ourDeaths: 10, ourTradedDeaths: 4, ourTradeKills: 4 },
  topClutchers: [],
  insights: [],
  comparisons: [comparison],
  proStatus: { status: 'Map', mapDemos: 12, demosNeeded: 0 },
  ...changes,
})

const stub = (data: MapAnalytics) => stubRoutes({ '/analytics': data })

describe('MapStatsTab', () => {
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false }))

  it('shows our number on the map next to the pro one and what to do', async () => {
    useAuthStore.setState({ role: 'Player' })
    stub(analytics())
    renderWithProviders(<MapStatsTab mapName="Mirage" />)

    expect(await screen.findByText('Gorzej niż pro')).toBeInTheDocument()
    expect(screen.getByText('U nas').nextElementSibling).toHaveTextContent('1 z 10 (10%)')
    expect(screen.getByText('U pro').nextElementSibling).toHaveTextContent('30%')
    expect(screen.getByText('Ćwiczcie retake 3v3.')).toBeInTheDocument()
    expect(screen.getByText(/12 demek z Mirage/)).toBeInTheDocument()
  })

  it('tells the manager to upload pro demos when there is nothing to compare with', async () => {
    useAuthStore.setState({ role: 'Manager' })
    stub(analytics({ comparisons: [], proStatus: { status: 'None', mapDemos: 0, demosNeeded: 10 } }))
    renderWithProviders(<MapStatsTab mapName="Mirage" />)

    expect(await screen.findByText(/Nie mamy jeszcze z czym porównać tej mapy/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Wgraj demki pro' })).toHaveAttribute(
      'href',
      '/admin?tab=pro-demos',
    )
  })

  it('says why a map without our demos is empty', async () => {
    useAuthStore.setState({ role: 'Player' })
    stub(analytics({ matchesAnalyzed: 0 }))
    renderWithProviders(<MapStatsTab mapName="Mirage" />)

    expect(await screen.findByText(/Brak przeanalizowanych demek na tej mapie/)).toBeInTheDocument()
    expect(screen.getByText(/Demki dodaje trener lub manager/)).toBeInTheDocument()
  })
})
