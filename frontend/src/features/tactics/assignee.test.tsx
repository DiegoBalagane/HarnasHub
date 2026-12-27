import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes } from '../../test/stubRoutes'
import { assigneeValue, parseAssignee } from './assignee'
import { MyTacticPoints } from './components/MyTacticPoints'

describe('point assignee', () => {
  it('round-trips a player, a role and nobody', () => {
    for (const value of ['user:u1', 'role:AWPer', '']) {
      expect(assigneeValue(parseAssignee(value))).toBe(value)
    }
    expect(parseAssignee('role:AWPer')).toEqual({ assignedUserId: null, assignedRole: 'AWPer' })
  })
})

describe('MyTacticPoints', () => {
  it('lists my points and opens their tactic', async () => {
    stubRoutes({
      '/api/tactics': [
        {
          tacticId: 't1',
          tacticName: 'B',
          mapName: 'Mirage',
          side: 'T',
          number: 2,
          description: 'Smoke',
          nadeTitle: null,
        },
      ],
    })
    const onSelect = vi.fn()
    renderWithProviders(<MyTacticPoints onSelect={onSelect} />)

    await userEvent.click(await screen.findByRole('button', { name: /B · punkt 2/ }))

    expect(onSelect).toHaveBeenCalledWith('t1')
  })

  it('explains an empty list', async () => {
    stubRoutes({})
    renderWithProviders(<MyTacticPoints onSelect={vi.fn()} />)

    expect(await screen.findByText('Nie masz jeszcze punktów w taktykach.')).toBeInTheDocument()
  })
})
