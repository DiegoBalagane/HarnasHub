import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes } from '../../test/stubRoutes'
import { assigneeValue, parseAssignee } from './assignee'
import { MyTacticTasks } from './components/MyTacticTasks'

describe('point assignee', () => {
  it('round-trips a player, a role and nobody', () => {
    for (const value of ['user:u1', 'role:AWPer', '']) {
      expect(assigneeValue(parseAssignee(value))).toBe(value)
    }
    expect(parseAssignee('role:AWPer')).toEqual({ assignedUserId: null, assignedRole: 'AWPer' })
  })
})

describe('MyTacticTasks', () => {
  it('lists my tasks and opens their tactic', async () => {
    stubRoutes({
      '/api/tactics': [
        {
          tacticId: 't1',
          tacticName: 'B',
          mapName: 'Mirage',
          side: 'T',
          playerLabel: 'Wejście',
          stepNumber: 2,
          stepTitle: 'Wejście na A',
          second: 48,
          kind: 'Throw',
          description: 'Odcina pomoc.',
          nadeTitle: null,
        },
      ],
    })
    const onSelect = vi.fn()
    renderWithProviders(<MyTacticTasks onSelect={onSelect} />)

    await userEvent.click(
      await screen.findByRole('button', { name: /Rzut · moment 2 \(Wejście na A\) · 0:48/ }),
    )

    expect(onSelect).toHaveBeenCalledWith('t1', 2)
  })

  it('explains an empty list', async () => {
    stubRoutes({})
    renderWithProviders(<MyTacticTasks onSelect={vi.fn()} />)

    expect(await screen.findByText('Nie masz jeszcze przypisanej roli w taktykach.')).toBeInTheDocument()
  })
})
