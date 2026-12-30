import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { BestNade, BestPlays, BestTactic } from '../../../services/bestPlaysApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { setposCommand } from '../../nades/lineup'
import { comparedToAverage, tacticSummary } from '../labels'
import { defaultAssignees } from '../payloads'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'
import { BestPlaysTab } from './BestPlaysTab'

const nade: BestNade = {
  id: 1,
  type: 'Smoke',
  title: 'Dymna: T Spawn → Mid',
  purpose: 'Zasłania mid na czas zajęcia mida.',
  throwX: 0.1,
  throwY: 0.2,
  landX: 0.3,
  landY: 0.4,
  throwZone: 'T Spawn',
  landZone: 'Mid',
  medianSecond: 7,
  rounds: 12,
  series: 4,
  chanceChange: { value: 0.05, low: null, high: null },
  winRate: 0.6,
  expectedWinRate: 0.5,
  enemiesBlinded: null,
  teammatesBlinded: null,
  damage: null,
  evidence: 'Preliminary',
  lineup: null,
  existingNadeId: null,
}

const tactic: BestTactic = {
  id: 1,
  name: 'Zajęcie mida → wbicie na A',
  economy: 'FullBuy',
  evidence: 'Confirmed',
  players: [1, 2, 3, 4, 5].map((slot) => ({
    slot,
    label: `Rola ${slot}`,
    task: null,
    suggestedRole: slot === 1 ? 'EntryFragger' : 'Rifler',
  })),
  steps: [
    {
      phase: 'Setup',
      second: 0,
      title: 'Ustawienie',
      description: null,
      bombX: null,
      bombY: null,
      positions: [{ slot: 1, x: 0.5, y: 0.5, path: [], isRotation: false, note: null }],
      throws: [
        {
          slot: 1,
          type: 'Smoke',
          throwX: 0.1,
          throwY: 0.2,
          landX: 0.3,
          landY: 0.4,
          second: 7,
          purpose: 'Odcina pomoc z CT.',
          nadeEntryId: null,
          lineup: null,
          share: 0.8,
          effect: null,
        },
      ],
      points: [],
    },
  ],
  demoId: 'd1',
  roundNumber: 4,
  rounds: 14,
  wins: 9,
  series: 5,
  expectedWinRate: 0.52,
  winDifference: { value: 0.12, low: null, high: null },
  mainSite: 'A',
  plantShare: 0.8,
}

const plays: BestPlays = {
  version: 2,
  mapName: 'Mirage',
  side: 'T',
  chanceSource: 'Table',
  modelVersion: null,
  matches: 4,
  skippedMatches: 0,
  series: 4,
  rounds: 24,
  nades: [nade, { ...nade, id: 2, title: 'Flasha: A Ramp → site A', type: 'Flash' }],
  tactics: [tactic],
  nadesShortage: null,
  tacticsShortage: null,
}

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })

function stubApi(result: unknown = plays) {
  const fetchMock = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = String(input)
    if (url.endsWith('/best-plays/generate')) return json({ jobId: 'j1' }, 202)
    if (url.includes('/api/jobs/')) return json({ id: 'j1', status: 'Succeeded', progress: 100, result })
    if (url.includes('/api/nades'))
      return init?.method === 'POST' ? json({ id: 'n1', title: nade.title }) : json([])
    if (url.endsWith('/api/tactics')) return json({ id: 't1' })
    return json([])
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const posts = (fetchMock: ReturnType<typeof stubApi>, ending: string) =>
  fetchMock.mock.calls
    .filter(([url, init]) => init?.method === 'POST' && String(url).endsWith(ending))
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

  it('generates from pro demos with 5 grenades and 3 tactics by default', async () => {
    const fetchMock = stubApi()
    render('/playbook')

    await userEvent.click(screen.getByRole('button', { name: 'Generuj' }))

    expect(await screen.findByRole('heading', { name: tactic.name })).toBeInTheDocument()
    expect(posts(fetchMock, '/best-plays/generate')).toEqual([
      { mapName: 'Mirage', side: 'T', nadeCount: 5, tacticCount: 3 },
    ])
    expect(screen.queryByText('Nasze mecze')).not.toBeInTheDocument()
  })

  it('shows one result at a time with a counter', async () => {
    stubApi()
    render('/playbook?job=j1&view=nades')

    expect(await screen.findByRole('heading', { name: nade.title })).toBeInTheDocument()
    expect(screen.getByText('Granat 1 z 2')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Flasha: A Ramp → site A' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Następny wynik' }))

    expect(screen.getByText('Granat 2 z 2')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Flasha: A Ramp → site A' })).toBeInTheDocument()
    expect(screen.getByText('Brak danych o tym, jak rzucić.')).toBeInTheDocument()
  })

  it('treats a result of the old shape as expired', async () => {
    stubApi({ ...plays, version: undefined })
    render()

    expect(await screen.findByText('Wynik wygasł, wygeneruj ponownie.')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: tactic.name })).not.toBeInTheDocument()
  })

  it('saves a grenade with both of its spots', async () => {
    const fetchMock = stubApi()
    render('/playbook?job=j1&view=nades')

    await userEvent.click(await screen.findByRole('button', { name: 'Zapisz do biblioteki' }))
    await waitFor(() => expect(useSavedPlaysStore.getState().saved['j1:nade:1']).toBe('n1'))

    expect(posts(fetchMock, '/api/nades')[0]).toMatchObject({
      landingX: 0.3,
      landingY: 0.4,
      throwX: 0.1,
      throwY: 0.2,
    })
  })

  it('saves a tactic with its steps and then links to it', async () => {
    const fetchMock = stubApi()
    render()

    await userEvent.click(await screen.findByRole('button', { name: 'Zapisz do Playbooka' }))
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz taktykę' }))

    expect(await screen.findByRole('link', { name: 'Zapisano — otwórz taktykę' })).toHaveAttribute(
      'href',
      '/playbook?tab=tactics&map=Mirage&tactic=t1',
    )
    const [saved] = posts(fetchMock, '/api/tactics')
    expect(saved).toMatchObject({ name: tactic.name, addThrowsToNadeLibrary: true })
    expect(saved.steps[0].throws[0]).not.toHaveProperty('share')
    expect(saved.players[0]).toMatchObject({ slot: 1, assignedRole: 'EntryFragger' })
    expect(saved.players[1]).toMatchObject({ slot: 2, assignedRole: null })
  })
})

describe('best plays texts', () => {
  it('says how often a tactic was played, or that it is only an example', () => {
    expect(tacticSummary(tactic)).toBe('Zagrano w 14 rundach (5 spotkań pro), wygrano 9.')
    expect(tacticSummary({ ...tactic, evidence: 'Example' })).toBe(
      'Przykład z jednego meczu, nie powtarzalny schemat.',
    )
  })

  it('counts a grenade in rounds out of a hundred', () => {
    expect(comparedToAverage({ value: -0.02, low: -0.05, high: 0.01 })).toBe(
      'Na 100 rund ok. 2 wygrane mniej niż po przeciętnym rzucie. Przy tylu meczach: od 5 mniej do 1 więcej.',
    )
  })

  it('suggests a role only when one player alone would get it', () => {
    expect(defaultAssignees(tactic.players).map((assignee) => assignee.assignedRole)).toEqual([
      'EntryFragger',
      null,
      null,
      null,
      null,
    ])
  })

  it('builds the console command of a lineup', () => {
    expect(setposCommand({ x: 1.4, y: 2.6, z: 3, pitch: -10.25, yaw: 90 })).toBe(
      'setpos 1 3 3; setang -10.3 90.0 0',
    )
  })
})
