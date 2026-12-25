import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { MatchAnalysis } from '../../../services/matchAnalysisApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { MatchDeepAnalysisPanel } from './MatchDeepAnalysisPanel'

const clutch = (roundNumber: number, name: string, won: boolean, isOurs = true) => ({
  roundNumber,
  steamId64: name,
  name,
  versus: 2,
  won,
  isOurs,
})

const duel = (roundNumber: number, wonByUs: boolean) => ({
  roundNumber,
  ourSide: 'T',
  wonByUs,
  zone: null,
  killerName: 'a',
  victimName: 'b',
  killerX: 0.2,
  killerY: 0.2,
  victimX: 0.5,
  victimY: 0.5,
})

const analysis = {
  mapName: 'Mirage',
  hasZones: true,
  ourTeamResolved: true,
  trades: { ourDeaths: 0, ourTradedDeaths: 0, ourTradeKills: 0, opponentDeaths: 0, opponentTradedDeaths: 0 },
  clutches: {
    ourAttempts: 3,
    ourWon: 1,
    opponentAttempts: 1,
    opponentWon: 1,
    players: [
      { steamId64: 'Ala', name: 'Ala', attempts: 2, won: 1, bestWonVersus: 2 },
      { steamId64: 'Olek', name: 'Olek', attempts: 1, won: 0, bestWonVersus: 0 },
    ],
    clutches: [clutch(3, 'Ala', true), clutch(5, 'Olek', false), clutch(8, 'Rywal', true, false)],
  },
  openings: {
    duels: [duel(1, true), duel(2, false)],
    buckets: [
      { side: 'T', zone: 'Mid', won: 1, lost: 0 },
      { side: 'CT', zone: null, won: 2, lost: 3 },
    ],
    players: [],
  },
  flashes: { hasData: false, enemiesFlashed: 0, teamFlashes: 0, players: [] },
  grenades: null,
} as unknown as MatchAnalysis

async function renderPanel() {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string | URL | Request) =>
      String(input).endsWith('/analysis')
        ? new Response(JSON.stringify(analysis))
        : new Response('{"title":"brak"}', { status: 404 }),
    ),
  )
  renderWithProviders(<MatchDeepAnalysisPanel matchResultId="m1" />)
  await screen.findByRole('heading', { name: 'Clutche' })
}

describe('MatchDeepAnalysisPanel', () => {
  it('sums our clutches per player and lists only the won ones', async () => {
    await renderPanel()

    expect(screen.getByRole('row', { name: 'Ala 2 1' })).toBeInTheDocument()
    expect(screen.getByRole('row', { name: 'Olek 1 0' })).toBeInTheDocument()
    const won = within(screen.getByRole('list', { name: 'Wygrane clutche' })).getAllByRole('listitem')
    expect(won).toHaveLength(1)
    expect(won[0]).toHaveTextContent('R3')
    expect(won[0]).toHaveTextContent('Ala · 1v2')
  })

  it('opens the replay of a won clutch', async () => {
    await renderPanel()

    await userEvent.click(screen.getByRole('button', { name: 'Odtwórz rundę 3' }))

    expect(screen.getByRole('dialog', { name: /Odtwarzanie 2D/ })).toBeInTheDocument()
  })

  it('orders opening zones by the number of duels and explains the numbers', async () => {
    await renderPanel()

    expect(screen.getByText('wygrane–przegrane')).toBeInTheDocument()
    const zones = within(screen.getByRole('list', { name: 'Strefy otwarć' })).getAllByRole('listitem')
    expect(zones[0]).toHaveTextContent('CT · poza strefami')
    expect(zones[1]).toHaveTextContent('T · Mid')
  })

  it('explains the radar markers in words and labels each one', async () => {
    await renderPanel()

    const legend = screen.getByRole('list', { name: 'Legenda radaru' })
    expect(legend).toHaveTextContent('zielona (koło) = my zabiliśmy pierwsi')
    expect(legend).toHaveTextContent('czerwona (kwadrat) = zginął nasz')
    expect(screen.getByRole('img', { name: /^R1, wygrany/ })).toBeInTheDocument()
    expect(screen.getByRole('img', { name: /^R2, przegrany/ })).toBeInTheDocument()
  })
})
