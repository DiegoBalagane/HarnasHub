import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { ProTeamComparison } from '../../../services/matchAnalysisApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { ProInsightCard } from './ProInsightCard'

const comparison: ProTeamComparison = {
  code: 'entry-smokes-t',
  title: "Smoke'i przy wejściu",
  side: 'T',
  unit: 'Count',
  verdict: 'Different',
  ourText: '1',
  proText: '3 (zwykle 2–3)',
  action: "Dobierzcie brakujące smoke'i w bibliotece granatów.",
  ourValue: 1,
  proValue: 3,
  proLow: 2,
  proHigh: 3,
  proDemos: 12,
  allMaps: false,
  smallSample: true,
  rounds: [3],
}

describe('ProInsightCard', () => {
  it('says the verdict in words, the scale of the pro value and where to fix it', async () => {
    const onOpenRound = vi.fn()
    renderWithProviders(
      <ul>
        <ProInsightCard comparison={comparison} mapName="Mirage" rounds={[3]} onOpenRound={onOpenRound} />
      </ul>,
    )

    expect(screen.getByText('Inaczej niż pro')).toBeInTheDocument()
    expect(screen.getByText("Smoke'i przy wejściu: u nas 1, u pro 3 (zwykle 2–3).")).toBeInTheDocument()
    expect(screen.getByText('12 demek z Mirage')).toBeInTheDocument()
    expect(screen.getByText('Mało demek pro')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Otwórz bibliotekę granatów' })).toHaveAttribute(
      'href',
      '/playbook?tab=nades&map=Mirage',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Odtwórz rundę 3' }))

    expect(onOpenRound).toHaveBeenCalledWith(3)
  })

  it('has no scale and says the data is missing without a pro value', () => {
    renderWithProviders(
      <ul>
        <ProInsightCard
          comparison={{ ...comparison, verdict: 'NoReference', proText: null, action: null }}
          mapName="Mirage"
        />
      </ul>,
    )

    expect(screen.getByText('brak danych')).toBeInTheDocument()
    expect(screen.queryByText(/demek/)).toBeNull()
  })
})
