import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes } from '../../test/stubRoutes'
import { TasksPage } from './TasksPage'

describe('TasksPage', () => {
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false }))

  it.each([
    ['/tasks', 'Drużyna'],
    ['/tasks?view=mine', 'Moje'],
  ])('opens %s for the staff on the %s view', (route, selected) => {
    useAuthStore.setState({ role: 'Manager', isCoach: false })
    stubRoutes({})
    renderWithProviders(<TasksPage />, { route })

    expect(screen.getByRole('radio', { name: selected, checked: true })).toBeInTheDocument()
  })

  it.each([
    ['Manager', 'Zadania zawodników są w widoku „Drużyna”.'],
    ['Player', 'Trener doda je tutaj.'],
  ] as const)('explains an empty own list to a %s', async (role, text) => {
    useAuthStore.setState({ role, isCoach: false })
    stubRoutes({})
    renderWithProviders(<TasksPage />, { route: '/tasks?view=mine' })

    expect(await screen.findByText(text)).toBeInTheDocument()
  })
})
