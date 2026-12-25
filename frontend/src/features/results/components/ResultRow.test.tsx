import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { MatchResult } from '../../../services/resultsApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { ResultRow } from './ResultRow'

const match = (ourScore: number, opponentScore: number) =>
  ({
    id: 'm1',
    opponent: 'Rywal',
    ourScore,
    opponentScore,
    mapName: 'Mirage',
    notes: null,
    playedAtUtc: '2026-12-01T18:00:00Z',
  }) as unknown as MatchResult

describe('ResultRow', () => {
  it.each([
    [13, 7, 'Wygrana'],
    [9, 13, 'Przegrana'],
    [12, 12, 'Remis'],
  ])('names the outcome of %i:%i in words and draws no score bar', (us, them, outcome) => {
    renderWithProviders(
      <ul>
        <ResultRow result={match(us, them)} canManage={false} />
      </ul>,
    )

    expect(screen.getByText(outcome)).toBeInTheDocument()
    expect(screen.getByText(`${us}:${them}`)).toBeInTheDocument()
    expect(screen.queryByRole('img', { name: /Wynik/ })).toBeNull()
  })
})
