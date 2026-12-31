import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { PlayerTrendsPanel } from './PlayerTrendsPanel'

let allowed = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => allowed }))

const metric = (direction: string) => ({
  id: 'TradedDeaths:T',
  recentNumerator: 30,
  recentSample: 50,
  previousNumerator: 10,
  previousSample: 50,
  direction,
})

const player = (metrics: unknown[] = []) => ({
  steamId64: '1',
  playerName: 'Janosik',
  recentMatches: 10,
  previousMatches: metrics.length ? 10 : 2,
  metrics,
})

describe('PlayerTrendsPanel', () => {
  beforeEach(() => {
    allowed = true
  })

  afterEach(() => vi.unstubAllGlobals())

  it('shows each player with the clear changes', async () => {
    const fetchMock = mockFetch({ players: [player([metric('Better')])] })

    renderWithProviders(<PlayerTrendsPanel matchResultId="m1" />)

    expect(await screen.findByRole('heading', { name: 'Janosik' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Trendy graczy' })).toBeInTheDocument()
    expect(screen.getByText('lepiej')).toBeInTheDocument()
    expect(screen.getByText(/20% → 60%/)).toBeInTheDocument()
    expect(String(fetchMock.mock.calls[0][0])).toMatch(/\/api\/results\/m1\/insights\/trends$/)
  })

  it('names the players without enough data in one sentence', async () => {
    mockFetch({ players: [player(), { ...player(), steamId64: '2', playerName: 'Rumcajs' }] })

    renderWithProviders(<PlayerTrendsPanel matchResultId="m1" />)

    expect(await screen.findByText(/Za mało danych na trend/)).toHaveTextContent('Janosik, Rumcajs')
    expect(screen.queryByRole('article')).toBeNull()
  })

  it('reports a failed load and retries it', async () => {
    mockFetch({ title: 'Awaria' }, 500)

    renderWithProviders(<PlayerTrendsPanel matchResultId="m1" />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się wczytać trendu')

    mockFetch({ players: [player([metric('Better')])] })
    await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }))

    expect(await screen.findByRole('heading', { name: 'Janosik' })).toBeInTheDocument()
    expect(screen.queryByRole('alert')).toBeNull()
  })

  it('renders nothing without players', async () => {
    mockFetch({ players: [] })

    const { container } = renderWithProviders(<PlayerTrendsPanel matchResultId="m1" />)

    await waitFor(() => expect(container).toBeEmptyDOMElement())
  })

  it('renders nothing for players and asks for nothing', () => {
    allowed = false
    const fetchMock = mockFetch({ players: [player()] })

    const { container } = renderWithProviders(<PlayerTrendsPanel matchResultId="m1" />)

    expect(container).toBeEmptyDOMElement()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
