import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { StatsRecalculationTab } from './StatsRecalculationTab'

const preview = {
  applied: false,
  matchesChecked: 1,
  changes: [
    {
      matchResultId: 'm1',
      statId: 's1',
      playerName: 'Gracz 1',
      oldKast: 60,
      newKast: 70,
      oldRating: 1,
      newRating: 1.1,
      oldKills: 10,
      newKills: 10,
      oldDeaths: 8,
      newDeaths: 8,
      oldAssists: 2,
      newAssists: 2,
      oldEntryKills: 1,
      newEntryKills: 1,
      oldEntryDeaths: 0,
      newEntryDeaths: 0,
    },
  ],
  skipped: [{ matchResultId: 'm1', statId: 's2', playerName: 'Gracz 2', reason: 'ADR nie zgadza się.' }],
  matches: [{ matchResultId: 'm1', opponent: 'QA Rywal', playedAtUtc: '2026-12-20T17:38:00Z' }],
}

describe('StatsRecalculationTab', () => {
  it('shows the preview and applies only after a backup tick and a confirmation', async () => {
    const user = userEvent.setup()
    const fetchMock = mockFetch(preview)
    renderWithProviders(<StatsRecalculationTab />)

    await user.click(screen.getByRole('button', { name: 'Pokaż, co się zmieni' }))

    expect(await screen.findByText(/KAST 60 → 70/)).toBeInTheDocument()
    expect(screen.getByText(/Pominięto Gracz 2: ADR nie zgadza się/)).toBeInTheDocument()
    expect(screen.queryByText(/K 10 →/)).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Zastosuj zmiany' })).toBeDisabled()

    await user.click(screen.getByRole('checkbox', { name: 'Mam świeżą kopię bazy' }))
    await user.click(screen.getByRole('button', { name: 'Zastosuj zmiany' }))
    expect(fetchMock).toHaveBeenCalledTimes(1)

    await user.click(screen.getByRole('button', { name: 'Zapisz' }))
    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(String(fetchMock.mock.calls[1][0])).toContain('apply=true')
  })
})
