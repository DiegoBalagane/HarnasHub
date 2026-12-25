import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { finding, insights, ourMatch } from '../opponentDemo.fixtures'
import { DemoFindingsSection } from './DemoFindingsSection'

const render = (data = insights(), canManage = true, matches = [ourMatch()]) =>
  renderWithProviders(
    <DemoFindingsSection opponentName="Rival" insights={data} matches={matches} canManage={canManage} />,
  )

const emptySummary = { storageConfigured: true, matches: 0, matchesWithDemo: 0, includedDemos: 0, rounds: 0 }

describe('DemoFindingsSection', () => {
  it('shows eight findings with their samples and the rest on demand', async () => {
    const findings = Array.from({ length: 10 }, (_, index) => finding(`f${index}`))

    render(insights({ findings }))

    expect(screen.getAllByRole('listitem')).toHaveLength(8)
    expect(screen.getAllByText('18 z 24 rund T · 2 demki · pewność średnia')).toHaveLength(8)
    await userEvent.click(screen.getByRole('button', { name: 'Pokaż wszystkie (10)' }))
    expect(screen.getAllByRole('listitem')).toHaveLength(10)
  })

  it('offers adding demos when there is nothing at all, but not to a player', () => {
    const empty = insights({ summary: emptySummary, sources: [], findings: [] })

    const { unmount } = render(empty)
    expect(screen.getByText('Nie mamy jeszcze demek tego rywala')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Dodaj demki' })).toHaveAttribute(
      'href',
      '/?name=Rival&tab=demos',
    )
    unmount()

    render(empty, false)
    expect(screen.getByText('Poproś trenera o dodanie demek.')).toBeInTheDocument()
    expect(screen.queryByRole('link')).not.toBeInTheDocument()
  })

  it('links our matches when none of them has a demo', () => {
    render(insights({ summary: { ...emptySummary, matches: 3 }, sources: [], findings: [] }))

    expect(screen.getByText('Graliście z nimi 3 razy, żaden mecz nie ma demki')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Nuke\s*13:9/ })).toHaveAttribute('href', '/results/match-1')
  })

  it('says when the sample is too small', () => {
    render(insights({ summary: { ...emptySummary, includedDemos: 1, rounds: 4 }, findings: [] }))

    expect(screen.getByText('Za mało rund na wnioski (4)')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Przejdź do demek' })).toBeInTheDocument()
  })
})
