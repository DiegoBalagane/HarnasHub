import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { MatchSummaryPanel } from './MatchSummaryPanel'

let allowed = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => allowed }))

const tally = (accurate = 0, inaccurate = 0, irrelevant = 0) => ({
  accurate,
  inaccurate,
  irrelevant,
  total: accurate + inaccurate + irrelevant,
})

const insight = (code: string, tone: string, title: string, rounds: number[], ratings = tally()) => ({
  code,
  tone,
  title,
  detail: `${title} — opis`,
  sampleSize: rounds.length,
  rounds,
  weight: 1,
  ratings,
})

const summary = {
  status: 'Ready',
  rulesVersion: 1,
  overview: 'Wygrane rundy: 13 z 22 (T: 7 z 12, CT: 6 z 10).',
  wentWell: [insight('retakes', 'Positive', "Retake'i: 3/4", [14, 17])],
  wentBadly: [insight('buy-force', 'Negative', '0/4 wygranych na force buyu', [2, 5], tally(8, 1, 1))],
  practice: [
    {
      code: 'buy-force',
      title: 'Force buye',
      exercise: 'Ustalcie, kiedy forsujecie.',
      insightTitle: '0/4 wygranych na force buyu',
      rounds: [2, 5],
    },
  ],
}

const emptySummary = { ...summary, wentWell: [], wentBadly: [], practice: [] }

const replay = {
  roundNumber: 17,
  roundsCount: 22,
  positionsStatus: 'NotRecorded',
  mapName: null,
  kills: [],
  durationSeconds: 1,
}

function stubApi(stored: unknown, status = 200) {
  const fetchMock = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = String(input)
    if (url.endsWith('/summary')) {
      return new Response(JSON.stringify(stored), { status })
    }
    const body = url.includes('/insight-ratings')
      ? init?.method === 'PUT'
        ? {}
        : []
      : url.includes('/replay')
        ? replay
        : ['/round-comments', '/api/roster', '-materials', '/api/tasks'].some((part) => url.includes(part))
          ? []
          : {}
    return new Response(JSON.stringify(body), { status: 200 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const summaryRequests = (fetchMock: ReturnType<typeof stubApi>) =>
  fetchMock.mock.calls.filter(([url]) => String(url).endsWith('/summary')).length

const render = () => renderWithProviders(<MatchSummaryPanel matchResultId="m1" />)

const sectionOf = (name: string) => screen.getByRole('heading', { name }).parentElement!

describe('MatchSummaryPanel', () => {
  beforeEach(() => {
    allowed = true
  })

  it('shows the overview, the exercises and both lists with their rounds', async () => {
    stubApi(summary)

    render()

    expect(await screen.findByText(summary.overview)).toBeInTheDocument()
    expect(sectionOf('Do przećwiczenia')).toHaveTextContent('Ustalcie, kiedy forsujecie.')
    const badly = sectionOf('Co poszło źle')
    expect(badly).toHaveTextContent('0/4 wygranych na force buyu')
    expect(within(badly).getByRole('button', { name: 'Odtwórz rundę 5' })).toBeInTheDocument()
    expect(sectionOf('Co poszło dobrze')).toHaveTextContent("Retake'i: 3/4")
  })

  it('says how many ratings put an insight where it is', async () => {
    stubApi(summary)

    render()

    expect(
      await screen.findByText('Oceny z innych meczów: 10 (trafny 8, nietrafny 1, nieistotny 1)'),
    ).toBeInTheDocument()
    expect(sectionOf('Co poszło dobrze')).toHaveTextContent(
      'Brak ocen z innych meczów: kolejność wynika z samych rund.',
    )
  })

  it('saves a verdict under the code of the insight and asks for the ranking again', async () => {
    const fetchMock = stubApi(summary)

    render()
    await screen.findByText(summary.overview)
    const badly = sectionOf('Co poszło źle')
    await userEvent.click(await within(badly).findByRole('button', { name: 'Trafny' }))

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.some(
          ([url, init]) => init?.method === 'PUT' && String(url).endsWith('/insight-ratings/buy-force'),
        ),
      ).toBe(true),
    )
    await waitFor(() => expect(summaryRequests(fetchMock)).toBe(2))
  })

  it('announces a verdict that could not be saved', async () => {
    const working = stubApi(summary)
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request, init?: RequestInit) =>
        init?.method === 'PUT'
          ? new Response(JSON.stringify({ title: 'Nie zapisano oceny' }), { status: 500 })
          : working(input, init),
      ),
    )

    render()
    await screen.findByText(summary.overview)
    await userEvent.click(await within(sectionOf('Co poszło źle')).findByRole('button', { name: 'Trafny' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie zapisano oceny')
    expect(screen.getByText(summary.overview)).toBeInTheDocument()
  })

  it('turns a practice item into a task with the match as its source', async () => {
    stubApi(summary)

    render()
    await userEvent.click(await screen.findByRole('button', { name: 'Zrób z tego zadanie' }))

    const dialog = screen.getByRole('dialog', { name: 'Przydziel zadanie' })
    expect(within(dialog).getByLabelText('Tytuł zadania')).toHaveValue('Force buye')
    expect(dialog).toHaveTextContent('Z meczu: 0/4 wygranych na force buyu (rundy: 2, 5)')
  })

  it('opens the 2D replay of a round', async () => {
    const fetchMock = stubApi(summary)

    render()
    await userEvent.click(await screen.findByRole('button', { name: 'Odtwórz rundę 17' }))

    expect(screen.getByRole('dialog')).toHaveTextContent("Retake'i: 3/4")
    await waitFor(() =>
      expect(fetchMock.mock.calls.some(([url]) => String(url).endsWith('/rounds/17/replay'))).toBe(true),
    )
  })

  it('shows loading, then an error that can be retried', async () => {
    const fetchMock = stubApi({ title: 'Awaria' }, 500)

    render()

    expect(screen.getByText('Ładowanie podsumowania…')).toBeInTheDocument()
    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się wczytać podsumowania')
    await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }))

    await waitFor(() => expect(summaryRequests(fetchMock)).toBe(2))
  })

  it('explains an unrecognised team', async () => {
    stubApi({ ...emptySummary, status: 'TeamUnknown', overview: null })

    render()

    expect(await screen.findByText(/Nie rozpoznano naszej drużyny/)).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Co poszło źle' })).toBeNull()
  })

  it('says when the demo has too little data', async () => {
    stubApi({ ...emptySummary, overview: null })

    render()

    expect(await screen.findByText('Za mało danych w demce na podsumowanie.')).toBeInTheDocument()
  })

  it('says when nothing stands out', async () => {
    stubApi(emptySummary)

    render()

    expect(await screen.findAllByText('Nic się tu nie wyróżniło w tym meczu.')).toHaveLength(2)
    expect(screen.getByText('Brak pilnych rzeczy do przećwiczenia po tym meczu.')).toBeInTheDocument()
  })

  it('keeps the insights and hides the rating buttons when ratings fail to load', async () => {
    const working = stubApi(summary)
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request, init?: RequestInit) =>
        String(input).includes('/insight-ratings')
          ? new Response(JSON.stringify({ title: 'Awaria' }), { status: 500 })
          : working(input, init),
      ),
    )

    render()

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się wczytać ocen')
    expect(screen.getByText(summary.overview)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Trafny' })).toBeNull()
  })

  it('renders nothing for players and asks for nothing', () => {
    allowed = false
    const fetchMock = stubApi(summary)

    const { container } = render()

    expect(container).toBeEmptyDOMElement()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('puts our shares next to the pro values, and shows nothing without them', async () => {
    const comparison = {
      metric: 'Kast',
      side: 'CT',
      variant: null,
      ourNumerator: 34,
      ourSample: 50,
      ourValue: 0.68,
      proMedian: 0.74,
      proPercentile25: 0.7,
      proPercentile75: 0.78,
      proPlayers: 8,
      proSamples: 900,
      allMaps: true,
      smallSample: true,
    }
    stubApi({ ...summary, proComparisons: [comparison] })
    render()

    expect(await screen.findByText('KAST (CT): my 68%, pro mediana 74%')).toBeInTheDocument()
    expect(screen.getByText(/wszystkie mapy/)).toHaveTextContent('nasza próba: 50')
    expect(screen.getByText(/wszystkie mapy/)).toHaveTextContent('mała próba')
  })

  it('has no pro section without pro values', async () => {
    stubApi({ ...summary, proComparisons: [] })
    render()

    await screen.findByText(summary.overview)
    expect(screen.queryByRole('heading', { name: 'My a pro' })).not.toBeInTheDocument()
  })
})
