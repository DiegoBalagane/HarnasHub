import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'
import type { TacticDetail, TacticStep } from '../../../services/tacticsApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { TacticsTab } from './TacticsTab'

const step = (title: string, changes: Partial<TacticStep> = {}): TacticStep => ({
  phase: 'Other',
  second: null,
  title,
  description: null,
  bombX: null,
  bombY: null,
  positions: [{ slot: 2, x: 0.2, y: 0.2, path: [], isRotation: false, note: null }],
  throws: [],
  points: [],
  ...changes,
})

const tactic: TacticDetail = {
  id: 't1',
  mapName: 'Mirage',
  side: 'T',
  name: 'Wejście A',
  economy: 'FullBuy',
  note: null,
  createdByUserId: 'u1',
  mySlots: [2],
  players: [1, 2, 3, 4, 5].map((slot) => ({ slot, label: `Gracz ${slot}`, task: null })),
  steps: [
    step('Ustawienie'),
    step('Wejście na A', { points: [{ x: 0.5, y: 0.5, description: 'Uważaj na AWP', nadeEntryId: null }] }),
  ],
}

const stubTactic = () =>
  stubRoutes({
    '/api/tactics/effectiveness': { mapCalibrated: false, tactics: [] },
    '/api/tactics/t1': tactic,
    '/api/read-receipts': { isReadByMe: false, read: [], unread: [] },
  })

describe('TacticsTab', () => {
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false }))

  it('lets a player go through the moments, with their own place first and marked', async () => {
    useAuthStore.setState({ role: 'Player' })
    stubTactic()
    renderWithProviders(<TacticsTab />, { route: '/playbook?tactic=t1' })

    expect(await screen.findByRole('heading', { name: 'Ustawienie' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Gracz 2 (Ty)' })).toBeInTheDocument()
    expect(screen.queryByRole('radio', { name: 'Edycja' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Następny moment' }))

    expect(await screen.findByRole('heading', { name: 'Wejście na A' })).toBeInTheDocument()
    expect(screen.getByText('Uważaj na AWP')).toBeInTheDocument()

    await userEvent.keyboard('{ArrowLeft}')

    expect(await screen.findByRole('heading', { name: 'Ustawienie' })).toBeInTheDocument()
  })

  it('opens at the moment from the address', async () => {
    useAuthStore.setState({ role: 'Player' })
    stubTactic()
    renderWithProviders(<TacticsTab />, { route: '/playbook?tactic=t1&step=2' })

    expect(await screen.findByRole('heading', { name: 'Wejście na A' })).toBeInTheDocument()
  })

  it('lets a manager add a moment and save the whole tactic', async () => {
    useAuthStore.setState({ role: 'Manager' })
    const fetchMock = stubTactic()
    // Like the server, keeps what was saved and answers with it from then on.
    const answer = fetchMock.getMockImplementation()!
    let stored = tactic
    fetchMock.mockImplementation(async (input, init) => {
      if (!String(input).includes('/api/tactics/t1')) return answer(input, init)
      if (init?.method === 'PUT') stored = { ...stored, ...JSON.parse(String(init.body)) }
      return new Response(JSON.stringify(stored), { status: 200 })
    })
    renderWithProviders(<TacticsTab />, { route: '/playbook?tactic=t1' })

    await userEvent.click(await screen.findByRole('radio', { name: 'Edycja' }))
    await userEvent.click(screen.getByRole('button', { name: '+ Dodaj moment' }))
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz' }))

    const [saved] = writes(fetchMock)
    expect(saved.method).toBe('PUT')
    expect(saved.body.steps.map((s: TacticStep) => s.title)).toEqual([
      'Ustawienie',
      'Moment 3',
      'Wejście na A',
    ])
    expect(within(screen.getByRole('list', { name: 'Momenty' })).getAllByRole('button')).toHaveLength(3)
  })
})
