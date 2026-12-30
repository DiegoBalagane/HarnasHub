import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { BestPlays } from '../../../services/bestPlaysApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { setposCommand } from '../../nades/lineup'
import { formatInterval, formatPoints } from '../labels'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'
import { BestPlaysTab } from './BestPlaysTab'

const nade = {
  id: 1,
  type: 'Smoke' as const,
  title: 'Dymna na CT',
  description: 'opis',
  throwX: 0.1,
  throwY: 0.2,
  landX: 0.3,
  landY: 0.4,
  throwZone: null,
  landZone: null,
  medianSecond: 12,
  rounds: 12,
  series: 4,
  chanceChange: { value: 0.05, low: null, high: null },
  winRate: 0.6,
  expectedWinRate: 0.5,
  enemiesBlinded: null,
  teammatesBlinded: null,
  damage: null,
  evidence: 'Preliminary' as const,
  lineup: null,
  existingNadeId: null,
}

const tactic = {
  id: 1,
  name: 'Wejście na A',
  economy: 'FullBuy' as const,
  note: 'notatka',
  nades: [
    {
      type: 'Smoke' as const,
      title: 'Dymna',
      description: 'd',
      throwX: 0.1,
      throwY: 0.2,
      landX: 0.3,
      landY: 0.4,
      second: 9,
    },
  ],
  positions: [{ x: 0.5, y: 0.6, zone: 'A', share: 0.75 }],
  rounds: 8,
  series: 3,
  winRate: 0.75,
  expectedWinRate: 0.5,
  winDifference: { value: 0.25, low: null, high: null },
  plantShare: null,
  mainSite: null,
  evidence: 'Preliminary' as const,
}

const plays: BestPlays = {
  mapName: 'Mirage',
  side: 'T',
  source: 'Pro',
  chanceSource: 'Table',
  modelVersion: null,
  matches: 4,
  skippedMatches: 1,
  series: 4,
  rounds: 24,
  nades: [nade],
  tactics: [tactic],
  nadesShortage: 'Za mało rzutów na więcej granatów.',
  tacticsShortage: null,
}

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })

function stubApi(
  job: () => Response = () => json({ id: 'j1', status: 'Succeeded', progress: 100, result: plays }),
) {
  const fetchMock = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = String(input)
    if (url.endsWith('/best-plays/generate')) return json({ jobId: 'j1' }, 202)
    if (url.includes('/api/jobs/')) return job()
    if (url.includes('/import')) return json({ id: 't1' })
    if (url.includes('/api/nades'))
      return init?.method === 'POST' ? json({ id: 'n1', title: 'Dymna na CT' }) : json([])
    return json([])
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const posts = (fetchMock: ReturnType<typeof stubApi>, part: string) =>
  fetchMock.mock.calls
    .filter(([url, init]) => init?.method === 'POST' && String(url).includes(part))
    .map(([, init]) => JSON.parse(String(init!.body)))

const render = (route = '/playbook?job=j1') =>
  renderWithProviders(<BestPlaysTab mapName="Mirage" />, { route })

describe('BestPlaysTab', () => {
  beforeEach(() => useSavedPlaysStore.setState({ saved: {} }))

  it('blocks a map whose radar is not verified', () => {
    renderWithProviders(<BestPlaysTab mapName="Dust2" />)

    expect(screen.getByText('Radar tej mapy nie jest jeszcze sprawdzony.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Generuj' })).not.toBeInTheDocument()
  })

  it('generates with 5 grenades and 3 tactics by default', async () => {
    const fetchMock = stubApi()
    render('/playbook')

    await userEvent.click(screen.getByRole('button', { name: 'Generuj' }))

    expect(await screen.findByText('Dymna na CT')).toBeInTheDocument()
    expect(posts(fetchMock, '/best-plays/generate')).toEqual([
      { mapName: 'Mirage', side: 'T', source: 'Pro', nadeCount: 5, tacticCount: 3 },
    ])
  })

  it('clamps the counts and needs at least one of them', async () => {
    const fetchMock = stubApi()
    render('/playbook')
    const grenades = screen.getByRole('spinbutton', { name: /Granaty/ })
    const tactics = screen.getByRole('spinbutton', { name: /Taktyki/ })

    await userEvent.clear(grenades)
    await userEvent.clear(tactics)
    expect(screen.getByRole('button', { name: 'Generuj' })).toBeDisabled()
    expect(screen.getByRole('alert')).toHaveTextContent('co najmniej jeden')

    await userEvent.type(grenades, '99')
    await userEvent.click(screen.getByRole('button', { name: 'Generuj' }))

    await waitFor(() =>
      expect(posts(fetchMock, '/best-plays/generate')[0]).toMatchObject({ nadeCount: 20, tacticCount: 0 }),
    )
  })

  it('shows missing numbers as such and the reason for a shortage', async () => {
    stubApi()
    render()

    expect(await screen.findByText('Za mało rzutów na więcej granatów.')).toBeInTheDocument()
    expect(screen.getAllByText('brak danych').length).toBeGreaterThanOrEqual(3)
    expect(screen.getAllByText(/za mało serii, by podać przedział/).length).toBe(2)
    expect(screen.getByText(/Podłożenie:/)).toHaveTextContent('brak danych')
  })

  it('tells an expired result apart from a failed one', async () => {
    stubApi(() => json({ title: 'Nie ma' }, 404))
    render()

    expect(await screen.findByText('Wynik wygasł, wygeneruj ponownie.')).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows the error of a failed job', async () => {
    stubApi(() => json({ id: 'j1', status: 'Failed', progress: 10, result: null, error: 'Coś poszło źle' }))
    render()

    expect(await screen.findByRole('alert')).toHaveTextContent('Coś poszło źle')
  })

  it('does not show a result made for another map', async () => {
    stubApi(() =>
      json({ id: 'j1', status: 'Succeeded', progress: 100, result: { ...plays, mapName: 'Nuke' } }),
    )
    render()

    await waitFor(() => expect(screen.getByRole('button', { name: 'Generuj' })).toBeEnabled())
    expect(screen.queryByText('Dymna na CT')).not.toBeInTheDocument()
  })

  it('saves a grenade once, also after the page is opened again', async () => {
    const fetchMock = stubApi()
    const first = render()

    await userEvent.click(await screen.findByRole('button', { name: 'Zapisz do biblioteki' }))
    await waitFor(() => expect(useSavedPlaysStore.getState().saved['j1:nade:1']).toBe('n1'))
    first.unmount()
    render()

    await screen.findByText('Dymna na CT')
    expect(posts(fetchMock, '/api/nades')).toHaveLength(1)
    expect(posts(fetchMock, '/api/nades')[0]).toMatchObject({
      landingX: 0.3,
      landingY: 0.4,
      throwX: 0.1,
      throwY: 0.2,
    })
  })

  it('saves a tactic with its positions and then links to it', async () => {
    const fetchMock = stubApi()
    render()

    await userEvent.click(await screen.findByRole('button', { name: 'Zapisz do Playbooka' }))
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz taktykę' }))

    expect(await screen.findByRole('link', { name: 'Zapisano — otwórz taktykę' })).toHaveAttribute(
      'href',
      '/playbook?tab=tactics&map=Mirage&tactic=t1',
    )
    expect(posts(fetchMock, '/import')[0]).toMatchObject({
      name: 'Wejście na A',
      addToNadeLibrary: true,
      positions: [{ x: 0.5, y: 0.6, description: 'A (75% rund)' }],
      grenades: [{ throwerName: 'pro', title: 'Dymna', description: 'd' }],
    })
  })
})

describe('best plays labels', () => {
  it('writes points with a sign and an interval only when there is one', () => {
    expect(formatPoints(0.053)).toBe('+5,3')
    expect(formatPoints(-0.02)).toBe('−2')
    expect(formatInterval({ value: 0, low: -0.01, high: 0.02 })).toBe('od −1 do +2 p.p.')
  })

  it('builds the console command of a lineup', () => {
    const lineup = {
      x: 1.4,
      y: 2.6,
      z: 3,
      pitch: -10.25,
      yaw: 90,
      movement: 'Standing' as const,
      crouched: false,
    }

    expect(setposCommand(lineup)).toBe('setpos 1 3 3; setang -10.3 90.0 0')
  })
})
