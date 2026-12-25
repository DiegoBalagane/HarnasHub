import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { LastMatchCard } from './ResultCards'

describe('LastMatchCard', () => {
  it.each([
    [13, 7, 'Wygrana'],
    [9, 13, 'Przegrana'],
    [12, 12, 'Remis'],
  ])('names the outcome of %i:%i in words and draws no score bar', (ourScore, opponentScore, outcome) => {
    renderWithProviders(
      <LastMatchCard
        match={{
          matchResultId: 'm1',
          opponent: 'Rywal',
          ourScore,
          opponentScore,
          won: ourScore > opponentScore,
          mapName: 'Mirage',
          playedAtUtc: '2026-12-01T18:00:00Z',
        }}
      />,
    )

    expect(screen.getByText(outcome)).toBeInTheDocument()
    expect(screen.getByText(`${ourScore}:${opponentScore}`)).toBeInTheDocument()
    expect(screen.queryByRole('img')).toBeNull()
  })
})
