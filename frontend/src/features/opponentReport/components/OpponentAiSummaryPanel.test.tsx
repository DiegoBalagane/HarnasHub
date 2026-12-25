import { screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { OpponentAiSummary } from '../../../services/opponentDemoInsightsApi'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { OpponentAiSummaryPanel } from './OpponentAiSummaryPanel'

const summary = (status: OpponentAiSummary['status'], points: OpponentAiSummary['points'] = []) => ({
  status,
  generatedAtUtc: null,
  points,
})

const points: OpponentAiSummary['points'] = [
  {
    text: 'Grają głównie A.',
    confidence: 'Low',
    evidence: [{ id: 'Mirage:T:Target:A', count: 8, sample: 10 }],
  },
]

function render(role: string, body: unknown) {
  useAuthStore.setState({ role, isCoach: false })
  const fetchMock = mockFetch(body)
  const view = renderWithProviders(<OpponentAiSummaryPanel opponentName="Rival" />)
  return { fetchMock, ...view }
}

describe('OpponentAiSummaryPanel', () => {
  afterEach(() => {
    useAuthStore.setState({ role: null })
    vi.unstubAllGlobals()
  })

  it('shows a ready summary with its evidence to a player, without the button', async () => {
    render('Player', summary('Ready', points))

    expect(await screen.findByText('Grają głównie A.')).toBeInTheDocument()
    expect(screen.getByText('Mirage T: cel A 8/10 · pewność niska')).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('shows a player nothing while there is no summary', async () => {
    const { fetchMock, container } = render('Player', summary('NotGenerated'))

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(container).toBeEmptyDOMElement()
  })

  it.each([
    ['NotGenerated', 'Nie ma jeszcze podsumowania AI dla aktualnych danych.'],
    ['Failed', 'Nie udało się wygenerować podsumowania AI. Spróbuj ponownie później.'],
    ['CostLimitExceeded', 'Zapytanie przekroczyłoby limit kosztu, więc nie zostało wysłane.'],
  ] as const)('lets a manager generate after %s', async (status, message) => {
    render('Manager', summary(status))

    expect(await screen.findByText(message)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Generuj podsumowanie AI' })).toBeEnabled()
  })

  it('offers no button when the sample is too small', async () => {
    render('Manager', summary('NotEnoughData'))

    expect(await screen.findByText('Za mało rund z demek na podsumowanie AI.')).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('renders nothing without an AI key', async () => {
    const { fetchMock, container } = render('Manager', summary('NotConfigured'))

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(container).toBeEmptyDOMElement()
  })
})
