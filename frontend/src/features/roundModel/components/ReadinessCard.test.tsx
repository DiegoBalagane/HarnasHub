import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { ReadinessCard } from './ReadinessCard'

const data = {
  stage: 'GateFailed' as const,
  matches: { have: 120, need: 100, missing: 0 },
  rounds: { have: 2400, need: 2000, missing: 0 },
  series: 8,
  proDemos: 100,
  ownMatches: 20,
  ownMatchesUnusable: [{ count: 2, reason: 'plik nieczytelny' }],
  matchesSinceLastTraining: 0,
  failedChecks: [{ check: 'Calibration' as const, reason: 'Zła kalibracja', advice: 'Dodaj demki.' }],
  ownMatchesReadyForKeyMoments: 18,
  nextStep: 'Wersja 2 nie spełnia warunków.',
}

describe('ReadinessCard', () => {
  it('marks the current step and shows what is in the way', () => {
    renderWithProviders(<ReadinessCard data={data} />)

    expect(screen.getByRole('status')).toHaveTextContent('Wersja 2 nie spełnia warunków.')
    expect(
      screen.getAllByRole('listitem').find((item) => item.getAttribute('aria-current') === 'step'),
    ).toHaveTextContent('3. Warunki włączenia')
    expect(screen.getByText(/Nasze mecze do sprawdzenia: 20/)).toBeInTheDocument()
    expect(screen.getByText(/Nasze mecze pominięte: 2/)).toBeInTheDocument()
    expect(screen.getByText('Dodaj demki.')).toBeInTheDocument()
    expect(screen.getByText(/Zadziałają dla naszych meczów: 18/)).toBeInTheDocument()
  })
})
