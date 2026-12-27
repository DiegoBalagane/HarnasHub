import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { NadeSkillBar } from './NadeSkillBar'

let isStaff = false
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => isStaff }))

const skills = [
  { nadeEntryId: 'n1', userId: 'me', name: 'Ja', level: 'Known' },
  { nadeEntryId: 'n1', userId: 'b', name: 'Bob', level: 'Practising' },
]

describe('NadeSkillBar', () => {
  beforeEach(() => {
    isStaff = false
    useAuthStore.setState({ userId: 'me' })
  })

  it('marks my level and clears it on a second press', async () => {
    const fetchMock = stubRoutes({ skill: skills })
    renderWithProviders(<NadeSkillBar nadeId="n1" />)

    const known = await screen.findByRole('button', { name: 'Umiem' })
    expect(known).toHaveAttribute('aria-pressed', 'true')
    expect(screen.queryByText(/Bob/)).not.toBeInTheDocument()

    await userEvent.click(known)

    await waitFor(() => expect(writes(fetchMock)[0]).toMatchObject({ method: 'PUT', body: { level: null } }))
  })

  it('shows the staff who knows the grenade', async () => {
    isStaff = true
    stubRoutes({ skill: skills })
    renderWithProviders(<NadeSkillBar nadeId="n1" />)

    expect(await screen.findByText('Umiem: Ja')).toBeInTheDocument()
    expect(screen.getByText('Ćwiczę: Bob')).toBeInTheDocument()
  })
})
