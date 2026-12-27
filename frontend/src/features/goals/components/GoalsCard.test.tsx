import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { GoalsCard } from './GoalsCard'

let isStaff = false
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => isStaff }))

const goal = { id: 'g1', userId: 'me', metric: 'Kast', target: 70, matches: 5, metCount: 2, values: [60, 80] }

describe('GoalsCard', () => {
  beforeEach(() => {
    isStaff = false
  })

  it('shows the progress of a goal and removes it', async () => {
    const fetchMock = stubRoutes({ '/api/goals': [goal] })
    renderWithProviders(<GoalsCard />)

    expect(await screen.findByText(/2 z 5 meczów spełnia cel/)).toBeInTheDocument()
    expect(screen.queryByRole('combobox', { name: 'Czyje cele' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Usuń cel' }))

    await waitFor(() => expect(writes(fetchMock)[0]).toMatchObject({ method: 'DELETE' }))
  })

  it('lets the staff pick a player, without guests, and set a goal for them', async () => {
    isStaff = true
    const fetchMock = stubRoutes({
      '/api/goals': [],
      '/api/roster': [
        { id: 'p1', displayName: 'Ann', inGameNickname: null, role: 'Player' },
        { id: 'g', displayName: 'Gość', inGameNickname: null, role: 'Guest' },
      ],
    })
    renderWithProviders(<GoalsCard />)

    await screen.findByRole('option', { name: 'Ann' })
    expect(screen.queryByRole('option', { name: 'Gość' })).not.toBeInTheDocument()
    await userEvent.selectOptions(screen.getByRole('combobox', { name: 'Czyje cele' }), 'p1')
    await userEvent.type(screen.getByRole('spinbutton', { name: /Co najmniej/ }), '75')
    await userEvent.click(screen.getByRole('button', { name: 'Ustaw cel' }))

    await waitFor(() =>
      expect(writes(fetchMock)[0]?.body).toEqual({ userId: 'p1', metric: 'Kast', target: 75, matches: 5 }),
    )
  })
})
