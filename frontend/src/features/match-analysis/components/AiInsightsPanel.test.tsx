import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useJobStore } from '../../jobs/stores/useJobStore'
import { AiInsightsPanel } from './AiInsightsPanel'

let allowed = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => allowed }))

const finding = (type: string, text: string) => ({
  steamId64: '1',
  playerName: 'Janosik',
  type,
  text,
  metrics: [{ id: 'Clutches:T:1v1', numerator: 1, sample: 2 }],
  rounds: [4, 9],
  confidence: 'low',
  key: `ai-${type}`,
})

const report = (status: string, findings: unknown[] = []) => ({
  status,
  generatedAtUtc: null,
  rejectedCount: 0,
  findings,
  players: [{ steamId64: '1', playerName: 'Janosik' }],
})

const trends = (metrics: unknown[] = []) => ({
  players: [{ steamId64: '1', recentMatches: 10, previousMatches: metrics.length ? 10 : 2, metrics }],
})

function stubApi(stored: unknown, jobResult?: unknown, trend: unknown = trends()) {
  const fetchMock = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = String(input)
    const body = url.includes('/api/jobs/')
      ? {
          id: 'j1',
          kind: 'match-analysis.ai-insights',
          status: 'Succeeded',
          progress: 100,
          result: jobResult,
        }
      : url.endsWith('/trends')
        ? trend
        : url.includes('/insight-ratings')
          ? init?.method === 'PUT'
            ? {}
            : []
          : url.includes('/replay')
            ? {
                roundNumber: 4,
                roundsCount: 20,
                positionsStatus: 'NotRecorded',
                mapName: null,
                kills: [],
                durationSeconds: 1,
              }
            : init?.method === 'POST'
              ? { jobId: 'j1' }
              : stored
    return new Response(JSON.stringify(body), { status: 200 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

describe('AiInsightsPanel', () => {
  beforeEach(() => {
    allowed = true
    useJobStore.setState({ jobsBySlot: {}, handledJobIds: {} })
  })

  it('splits a player into both sections with the evidence', async () => {
    stubApi(report('Ready', [finding('keep', 'Trzymaj tak dalej.'), finding('improve', 'Ćwicz wejścia.')]))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByRole('heading', { name: 'Janosik' })).toBeInTheDocument()
    const improve = screen.getByRole('heading', { name: 'Do poprawy' }).parentElement!
    const keep = screen.getByRole('heading', { name: 'Do zachowania' }).parentElement!
    expect(improve).toHaveTextContent('Ćwicz wejścia.')
    expect(keep).toHaveTextContent('Trzymaj tak dalej.')
    expect(improve).toHaveTextContent('Clutche (T, 1v1): 1/2')
    expect(improve).toHaveTextContent('Pewność: niska')
  })

  it('rates a finding under its key', async () => {
    const fetchMock = stubApi(report('Ready', [finding('improve', 'Ćwicz wejścia.')]))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)
    await userEvent.click(await screen.findByRole('button', { name: 'Trafny' }))

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.some(
          ([url, init]) => init?.method === 'PUT' && String(url).endsWith('/insight-ratings/ai-improve'),
        ),
      ).toBe(true),
    )
  })

  it('opens the 2D replay of an evidence round', async () => {
    const fetchMock = stubApi(report('Ready', [finding('improve', 'Ćwicz wejścia.')]))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)
    await userEvent.click(await screen.findByRole('button', { name: 'Odtwórz rundę 9' }))

    expect(screen.getByRole('dialog')).toHaveTextContent('Janosik')
    await waitFor(() =>
      expect(fetchMock.mock.calls.some(([url]) => String(url).endsWith('/rounds/9/replay'))).toBe(true),
    )
  })

  it('shows clear trend changes', async () => {
    const metric = {
      id: 'TradedDeaths:T',
      recentNumerator: 30,
      recentSample: 50,
      previousNumerator: 10,
      previousSample: 50,
      direction: 'Better',
    }
    stubApi(report('Ready', []), undefined, trends([metric]))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText('▲ lepiej')).toBeInTheDocument()
    expect(screen.getByText(/20% → 60%/)).toBeInTheDocument()
  })

  it('says when there is not enough data', async () => {
    stubApi(report('Ready'))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText(/model nie podał wniosków/)).toBeInTheDocument()
    expect(screen.getAllByText('Za mało danych, by coś tu wskazać.')).toHaveLength(2)
    expect(await screen.findByText(/Za mało danych na trend/)).toBeInTheDocument()
  })

  it('shows loading, then an error with a retry', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response(JSON.stringify({ title: 'Awaria' }), { status: 500 })),
    )

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(screen.getByText('Ładowanie raportu AI…')).toBeInTheDocument()
    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się wczytać raportu AI')
    expect(screen.getByRole('button', { name: 'Spróbuj ponownie' })).toBeInTheDocument()
  })

  it('starts a generation and explains a failed one', async () => {
    const fetchMock = stubApi(report('NotGenerated'), report('Failed'))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)
    await userEvent.click(await screen.findByRole('button', { name: 'Generuj wnioski AI' }))

    await waitFor(() => expect(screen.getByText(/Nie udało się wygenerować/)).toBeInTheDocument())
    expect(
      fetchMock.mock.calls.some(
        ([url, init]) => init?.method === 'POST' && String(url).endsWith('/insights/ai'),
      ),
    ).toBe(true)
  })

  it('offers no button without an API key', async () => {
    stubApi(report('NotConfigured'))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText(/AI jest wyłączone/)).toBeInTheDocument()
    expect(screen.queryByRole('button')).toBeNull()
  })

  it('renders nothing for players and asks for nothing', () => {
    allowed = false
    const fetchMock = stubApi(report('Ready'))

    const { container } = renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(container).toBeEmptyDOMElement()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
