import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { mockFetch, renderWithProviders } from '../../test/renderWithProviders'
import { StatsPage } from './StatsPage'

describe('StatsPage', () => {
  it('shows one empty state with a way to add a demo when there are no matches', async () => {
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
