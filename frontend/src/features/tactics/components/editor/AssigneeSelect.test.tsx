import { screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../../test/renderWithProviders'
import { stubRoutes } from '../../../../test/stubRoutes'
import { AssigneeSelect } from './AssigneeSelect'

const member = (id: string, nickname: string, isCoach = false, rosterSlot: string | null = null) => ({
  id,
  displayName: nickname,
  inGameNickname: nickname,
  role: 'Player',
  isCoach,
  rosterSlot,
})

const roster = [member('p1', 'Kowal'), member('c1', 'Stary', true), member('c2', 'Grający', true, 'Main')]

describe('AssigneeSelect', () => {
  it('offers only those who play', async () => {
    stubRoutes({ '/api/roster': roster })
    renderWithProviders(<AssigneeSelect label="Kto gra" value={{}} onChange={vi.fn()} />)

    expect(await screen.findByRole('option', { name: 'Kowal' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Grający' })).toBeInTheDocument()
    expect(screen.queryByRole('option', { name: /Stary/ })).not.toBeInTheDocument()
  })

  it('keeps a coach assigned earlier selected and marked', async () => {
    stubRoutes({ '/api/roster': roster })
    renderWithProviders(
      <AssigneeSelect label="Kto gra" value={{ assignedUserId: 'c1' }} onChange={vi.fn()} />,
    )

    expect(await screen.findByRole('option', { name: 'Stary (trener, nie gra)' })).toBeInTheDocument()
    expect(screen.getByRole('combobox', { name: 'Kto gra' })).toHaveValue('user:c1')
  })
})
