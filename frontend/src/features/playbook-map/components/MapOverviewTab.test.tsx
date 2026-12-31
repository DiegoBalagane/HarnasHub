import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { MapOverviewTab } from './MapOverviewTab'

const position = (id: string, note: string) => ({
  id,
  userId: 'me',
  displayName: 'Ja',
  inGameNickname: 'Ja',
  teamRole: null,
  pinColor: null,
  pinMark: null,
  label: 'Kotwica B',
  x: 0.5,
  y: 0.5,
  note,
})

const rule = (topic: string, mapName: string | null, text: string) => ({
  topic,
  mapName,
  text,
  updatedAtUtc: '2026-12-31T10:00:00Z',
})

const stub = (rules: unknown[] = []) =>
  stubRoutes({
    'text-annotations': [],
    '/Mirage/CT': [position('c1', 'Trzymaj B.')],
    '/api/tactics/my-tasks': [],
    '/api/playbook-rules': rules,
  })

describe('MapOverviewTab', () => {
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false, userId: null }))

  it('shows a player their spot and changes everything with the side', async () => {
    useAuthStore.setState({ role: 'Player', userId: 'me' })
    stub([rule('Retake', null, 'Czekamy na flasha.')])
    renderWithProviders(<MapOverviewTab mapName="Mirage" onSelectMap={() => {}} />)

    const tasks = await screen.findByRole('region', { name: 'Twoje zadania' })
    expect(within(tasks).getByText('Kotwica B')).toBeInTheDocument()
    expect(within(tasks).getByText('Trzymaj B.')).toBeInTheDocument()
    expect(await screen.findByText('Czekamy na flasha.')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('radio', { name: 'T' }))

    expect(await screen.findByText(/Trener nie przypisał Ci jeszcze zadań/)).toBeInTheDocument()
    expect(screen.queryByText('Czekamy na flasha.')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /zasadę/ })).not.toBeInTheDocument()
  })

  it('lists what I play in the tactics of the side and the grenades I need for it', async () => {
    useAuthStore.setState({ role: 'Player', userId: 'me' })
    const task = {
      tacticId: 't1',
      tacticName: 'Obrona B',
      mapName: 'Mirage',
      side: 'CT',
      playerLabel: 'Kotwica',
      stepNumber: null,
      stepTitle: null,
      second: null,
      kind: 'Player',
      description: 'Trzymasz wejście.',
      nadeTitle: null,
      economy: 'FullBuy',
      nadeEntryId: null,
    }
    stubRoutes({
      'text-annotations': [],
      '/Mirage/CT': [],
      '/api/tactics/my-tasks': [task, { ...task, kind: 'Throw', nadeTitle: 'Smoke B', nadeEntryId: 'n1' }],
      '/api/playbook-rules': [],
    })
    renderWithProviders(<MapOverviewTab mapName="Mirage" onSelectMap={() => {}} />)

    const tactics = await screen.findByRole('list', { name: 'Taktyki: Full' })
    expect(within(tactics).getByRole('link')).toHaveTextContent('Obrona B · Grasz: KotwicaTrzymasz wejście.')
    const nades = screen.getByRole('list', { name: 'Twoje granaty' })
    expect(within(nades).getByRole('link', { name: 'Smoke B' })).toBeInTheDocument()
    expect(await within(nades).findByRole('button', { name: 'Umiem' })).toBeInTheDocument()
    expect(within(nades).getByRole('button', { name: 'Ćwiczę' })).toBeInTheDocument()
  })

  it('shows the rule of the map in place of the general one', async () => {
    useAuthStore.setState({ role: 'Player', userId: 'me' })
    stub([rule('Economy', null, 'Ogólne kupno'), rule('Economy', 'Mirage', 'Kupno na Mirage')])
    renderWithProviders(<MapOverviewTab mapName="Mirage" onSelectMap={() => {}} />)

    expect(await screen.findByText('Kupno na Mirage')).toBeInTheDocument()
    expect(screen.queryByText('Ogólne kupno')).not.toBeInTheDocument()
  })

  it('lets the staff write a rule for every map', async () => {
    useAuthStore.setState({ role: 'Manager', userId: 'boss' })
    const fetchMock = stub()
    renderWithProviders(<MapOverviewTab mapName="Mirage" onSelectMap={() => {}} />)

    await userEvent.click(await screen.findByRole('button', { name: 'Dodaj zasadę: Kupno' }))
    await userEvent.type(screen.getByRole('textbox', { name: 'Kupno', hidden: true }), 'Force po pistolówce.')
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz', hidden: true }))

    expect(writes(fetchMock)[0]?.body).toEqual({
      mapName: null,
      topic: 'Economy',
      text: 'Force po pistolówce.',
    })
  })
})
