import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { mockFetch, renderWithProviders } from '../../test/renderWithProviders'
import { TeamInfoPage } from './TeamInfoPage'

const entries = [
  {
    id: '1',
    category: 'Discord',
    title: 'Discord serwera',
    value: 'https://discord.gg/abc',
    isSecret: false,
    sortOrder: 0,
    updatedAtUtc: '2026-01-01T00:00:00Z',
  },
  {
    id: '2',
    category: 'Serwery',
    title: 'Serwer treningowy',
    value: 'connect 1.2.3.4:27015',
    isSecret: true,
    sortOrder: 0,
    updatedAtUtc: '2026-01-01T00:00:00Z',
  },
]

describe('TeamInfoPage', () => {
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false }))

  it('groups entries by category and hides management controls from players', async () => {
    useAuthStore.setState({ role: 'Player', isCoach: false })
    mockFetch(entries)

    renderWithProviders(<TeamInfoPage />)

    expect(await screen.findByRole('heading', { name: 'Discord' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Serwery' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: '+ Dodaj wpis' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Więcej/ })).not.toBeInTheDocument()
  })

  it('shows add, edit, delete and reorder controls to a Manager', async () => {
    useAuthStore.setState({ role: 'Manager', isCoach: false })
    mockFetch(entries)

    renderWithProviders(<TeamInfoPage />)

    expect(await screen.findByRole('button', { name: 'Więcej: Discord serwera' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: '+ Dodaj wpis' })).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Więcej: Serwer treningowy' }))
    expect(screen.getByRole('menuitem', { name: 'Usuń' })).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: 'Przenieś wyżej' })).toBeDisabled()
  })

  it('shows the empty state with example placeholders', async () => {
    useAuthStore.setState({ role: 'Player', isCoach: false })
    mockFetch([])

    renderWithProviders(<TeamInfoPage />)

    expect(await screen.findByText(/Brak wpisów/)).toBeInTheDocument()
    expect(screen.getByText('Serwer treningowy')).toBeInTheDocument()
  })
})
