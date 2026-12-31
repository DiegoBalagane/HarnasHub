import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { MatchInsightsPanel } from './MatchInsightsPanel'

let canRate = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => canRate }))

const insights = [
  { code: 'pistols', tone: 'Neutral', title: 'Pistolówki: 1/2', detail: 'R1, R13', sampleSize: 2 },
]

function stubApi(ratings: unknown[] = []) {
  const fetchMock = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = String(input)
    const body = url.endsWith('/insights')
      ? insights
      : url.includes('/pro-status')
        ? { status: 'None', mapDemos: 0, demosNeeded: 10 }
        : url.endsWith('/timeline')
          ? { mapName: 'Mirage' }
          : !init?.method || init.method === 'GET'
            ? ratings
            : {}
    return new Response(JSON.stringify(body), { status: 200 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const sent = (fetchMock: ReturnType<typeof stubApi>, method: string) =>
  fetchMock.mock.calls.find(([, init]) => init?.method === method)

describe('MatchInsightsPanel ratings', () => {
  beforeEach(() => {
    canRate = true
  })

  it('saves a verdict for an insight', async () => {
    const fetchMock = stubApi()

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)
    await userEvent.click(await screen.findByRole('button', { name: 'Nietrafny' }))

    await waitFor(() => expect(sent(fetchMock, 'PUT')).toBeDefined())
    const [url, init] = sent(fetchMock, 'PUT')!
    expect(String(url)).toContain('/api/results/m1/insight-ratings/pistols')
    expect(JSON.parse(String(init?.body))).toEqual({ verdict: 'Inaccurate', importance: null, comment: null })
  })

  it('shows the saved verdict and sends an added comment with it', async () => {
    const fetchMock = stubApi([
      { id: 'r1', insightCode: 'pistols', verdict: 'Accurate', importance: 2, comment: null, isMine: true },
    ])

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)
    expect(await screen.findByRole('button', { name: 'Trafny' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.type(screen.getByRole('textbox', { name: 'Komentarz' }), 'zgadza się')
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz' }))

    await waitFor(() => expect(sent(fetchMock, 'PUT')).toBeDefined())
    expect(JSON.parse(String(sent(fetchMock, 'PUT')![1]?.body))).toEqual({
      verdict: 'Accurate',
      importance: 2,
      comment: 'zgadza się',
    })
  })

  it('adds a missed finding', async () => {
    const fetchMock = stubApi()

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)
    await userEvent.type(await screen.findByRole('textbox', { name: 'Własny wniosek' }), 'brak smoke na A')
    await userEvent.click(screen.getByRole('button', { name: 'Dodaj wniosek' }))

    await waitFor(() => expect(sent(fetchMock, 'POST')).toBeDefined())
    expect(String(sent(fetchMock, 'POST')![0])).toContain('/insight-ratings/missed')
  })

  it('offers no rating controls to players and does not ask for ratings', async () => {
    canRate = false
    const fetchMock = stubApi()

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText('Pistolówki: 1/2')).toBeInTheDocument()
    expect(screen.queryByRole('button')).toBeNull()
    expect(fetchMock.mock.calls.some(([url]) => String(url).includes('insight-ratings'))).toBe(false)
  })

  it('lets the coach show a finding to the players', async () => {
    const fetchMock = stubApi([
      { id: 'r9', insightCode: null, verdict: null, importance: null, comment: 'Rotacje', isMine: true },
    ])

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)
    await userEvent.click(await screen.findByRole('button', { name: 'Pokaż zawodnikom' }))

    await waitFor(() => expect(sent(fetchMock, 'PUT')).toBeDefined())
    const [url, init] = sent(fetchMock, 'PUT')!
    expect(String(url)).toContain('/api/results/m1/insight-ratings/r9/sharing')
    expect(JSON.parse(String(init?.body))).toEqual({ shared: true })
  })

  it('shows a player the shared notes and marks a small sample', async () => {
    canRate = false
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request) => {
        const body = String(input).endsWith('/coach-notes')
          ? [{ id: 'r9', text: 'Za późne rotacje', importance: 2 }]
          : [{ ...insights[0], isSmallSample: true }]
        return new Response(JSON.stringify(body), { status: 200 })
      }),
    )

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText('Za późne rotacje')).toBeInTheDocument()
    expect(await screen.findByText(/mało rund/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Pokaż zawodnikom' })).not.toBeInTheDocument()
  })
})

describe('MatchInsightsPanel without pro demos', () => {
  it('says which demos are missing, to players too', async () => {
    canRate = false
    stubApi()

    renderWithProviders(<MatchInsightsPanel matchResultId="m1" />)

    expect(await screen.findByText(/Nie mamy jeszcze z czym porównać tego meczu/)).toBeInTheDocument()
    expect(screen.getByText(/10 demek więcej z tej mapy/)).toBeInTheDocument()
  })
})
