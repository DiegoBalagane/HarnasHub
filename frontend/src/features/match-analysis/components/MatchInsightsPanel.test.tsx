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
    const body = url.endsWith('/insights') ? insights : !init?.method || init.method === 'GET' ? ratings : {}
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
})
