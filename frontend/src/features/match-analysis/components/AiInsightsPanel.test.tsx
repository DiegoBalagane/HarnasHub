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

    expect(await screen.findByText('lepiej')).toBeInTheDocument()
    expect(screen.getByText(/20% → 60%/)).toBeInTheDocument()
  })

  it('says when there is not enough data', async () => {
    stubApi(report('Ready'))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText(/model nie podał wniosków/)).toBeInTheDocument()
    expect(screen.getAllByText('Za mało danych, by coś tu wskazać.')).toHaveLength(2)
    expect(await screen.findByText(/Za mało danych na trend/)).toBeInTheDocument()
  })

  it.each([
    ['/trends', 'Nie udało się wczytać trendu'],
    ['/insight-ratings', 'Nie udało się wczytać ocen'],
  ])('reports a failed %s load once and retries it', async (path, message) => {
    const players = [
      { steamId64: '1', playerName: 'Janosik' },
      { steamId64: '2', playerName: 'Ondraszek' },
    ]
    const working = stubApi({ ...report('Ready'), players })
    let failing = true
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request, init?: RequestInit) =>
        failing && String(input).endsWith(path)
          ? new Response(JSON.stringify({ title: 'Awaria' }), { status: 500 })
          : working(input, init),
      ),
    )

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    const alerts = await screen.findAllByRole('alert', undefined, { timeout: 5000 })
    expect(alerts).toHaveLength(1)
    expect(alerts[0]).toHaveTextContent(message)

    failing = false
    await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }))

    await waitFor(() => expect(screen.queryByRole('alert')).toBeNull())
  })

  it('shows loading, then an error with a retry', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response(JSON.stringify({ title: 'Awaria' }), { status: 500 })),
    )

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(screen.getByText('Ładowanie danych graczy…')).toBeInTheDocument()
    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się wczytać danych graczy')
    expect(screen.getByRole('button', { name: 'Spróbuj ponownie' })).toBeInTheDocument()
    expect(screen.queryByRole('heading')).toBeNull()
  })

  it('forgets an earlier run once the key is gone', async () => {
    const working = stubApi(report('NotGenerated'), report('Failed'))
    let reads = 0
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
        // The first read has a key; the one after the finished job does not.
        if (String(input).endsWith('/insights/ai') && init?.method !== 'POST' && ++reads > 1) {
          return new Response(JSON.stringify(report('NotConfigured')), { status: 200 })
        }
        return working(input, init)
      }),
    )

    const { container } = renderWithProviders(<AiInsightsPanel matchResultId="m1" />)
    await userEvent.click(await screen.findByRole('button', { name: 'Generuj wnioski AI' }))

    expect(await screen.findByRole('heading', { name: 'Trendy graczy' })).toBeInTheDocument()
    expect(container).not.toHaveTextContent(/\bAI\b|Claude/)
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

  it('shows only the trends without an API key, with no word of the model', async () => {
    stubApi(report('NotConfigured'))

    const { container } = renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText(/Za mało danych na trend/)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Trendy graczy' })).toBeInTheDocument()
    expect(container).not.toHaveTextContent(/\bAI\b|Claude/)
    expect(screen.queryByRole('button')).toBeNull()
  })

  it('renders nothing without an API key and without players', async () => {
    const fetchMock = stubApi({ ...report('NotConfigured'), players: [] })

    const { container } = renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    await waitFor(() => expect(container).toBeEmptyDOMElement())
  })

  it.each(['NotConfigured', 'NotGenerated'])('shows the trend without a report (%s)', async (status) => {
    const metric = {
      id: 'TradedDeaths:T',
      recentNumerator: 30,
      recentSample: 50,
      previousNumerator: 10,
      previousSample: 50,
      direction: 'Better',
    }
    stubApi(report(status), undefined, trends([metric]))

    renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText('lepiej')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Janosik' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Do poprawy' })).toBeNull()
  })

  it('renders nothing for players and asks for nothing', () => {
    allowed = false
    const fetchMock = stubApi(report('Ready'))

    const { container } = renderWithProviders(<AiInsightsPanel matchResultId="m1" />)

    expect(container).toBeEmptyDOMElement()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
