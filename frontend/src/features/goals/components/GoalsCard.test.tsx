import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ConfirmHost } from '../../../components/ConfirmHost'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { GoalsCard } from './GoalsCard'

let isStaff = false
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => isStaff }))

const goal = { id: 'g1', userId: 'me', metric: 'Kast', target: 70, matches: 5, metCount: 2, values: [60, 80] }

describe('GoalsCard', () => {
  beforeEach(() => {
    isStaff = false
    useAuthStore.setState({ userId: 'me', isCoach: false })
  })

  it('shows the progress of a goal and removes it', async () => {
    const fetchMock = stubRoutes({ '/api/goals': [goal] })
    renderWithProviders(
      <>
        <GoalsCard />
        <ConfirmHost />
      </>,
    )

    expect(await screen.findByText(/2 z 5 meczów spełnia cel/)).toBeInTheDocument()
    expect(screen.queryByRole('combobox', { name: 'Czyje cele' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Usuń cel' }))
    expect(writes(fetchMock)).toHaveLength(0)
    await userEvent.click(screen.getByRole('button', { name: 'Usuń' }))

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

  it.each(['Bench', 'Main'])(
    'starts a coach (%s) on the whole team, with no goals of their own',
    async (slot) => {
      isStaff = true
      useAuthStore.setState({ userId: 'me', isCoach: true })
      stubRoutes({
        '/api/goals': [goal],
        '/api/roster': [
          {
            id: 'me',
            displayName: 'Trener',
            inGameNickname: null,
            role: 'Player',
            isCoach: true,
            rosterSlot: slot,
          },
          { id: 'p1', displayName: 'Ann', inGameNickname: null, role: 'Player', isCoach: false },
        ],
      })
      renderWithProviders(<GoalsCard />)

      expect(await screen.findByRole('heading', { name: 'Ann' })).toBeInTheDocument()
      expect(screen.getByRole('combobox', { name: 'Czyje cele' })).toHaveValue('team')
      expect(screen.queryByRole('option', { name: 'Moje' })).not.toBeInTheDocument()
      expect(screen.queryByRole('option', { name: 'Trener' })).not.toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Ustaw cel' })).not.toBeInTheDocument()
    },
  )
})
