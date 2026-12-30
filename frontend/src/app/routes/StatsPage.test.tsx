import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { mockFetch, renderWithProviders } from '../../test/renderWithProviders'
import { StatsPage } from './StatsPage'

describe('StatsPage', () => {
  afterEach(() => useAuthStore.setState({ role: null }))

  it('tells a player who adds demos instead of showing a button', async () => {
    useAuthStore.setState({ role: 'Player' })
    mockFetch([])
    renderWithProviders(<StatsPage />, { route: '/stats' })

    expect(await screen.findByText(/Demki dodaje trener lub manager\./)).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Dodaj demkę' })).not.toBeInTheDocument()
  })

  it('shows one empty state with a way to add a demo when there are no matches', async () => {
    useAuthStore.setState({ role: 'Manager' })
    mockFetch([])
    renderWithProviders(<StatsPage />, { route: '/stats' })

    expect(await screen.findByRole('link', { name: 'Dodaj demkę' })).toHaveAttribute('href', '/results')
    expect(screen.queryByText('Ranking zawodników')).not.toBeInTheDocument()
  })

  it('switches tabs', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request) =>
        String(input).includes('advanced')
          ? new Response(
              JSON.stringify({ matchesAnalyzed: 0, matchesSkipped: 0, players: [], mapCells: [], form: [] }),
            )
          : new Response('[]'),
      ),
    )
    renderWithProviders(<StatsPage />, { route: '/stats?tab=advanced' })

    expect(screen.getByRole('tab', { name: 'Zaawansowane' })).toHaveAttribute('aria-selected', 'true')
    await userEvent.click(screen.getByRole('tab', { name: 'Przegląd' }))
    expect(screen.getByRole('tab', { name: 'Przegląd' })).toHaveAttribute('aria-selected', 'true')
  })
})
