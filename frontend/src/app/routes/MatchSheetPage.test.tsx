import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes } from '../../test/stubRoutes'
import { MatchSheetPage } from './MatchSheetPage'

const event = { id: 'e1', title: 'Trening przed meczem', startsAtUtc: '2026-12-30T18:00:00Z', opponent: null }

describe('MatchSheetPage', () => {
  it('says when the event does not exist', async () => {
    stubRoutes({ '/api/calendar/events': [event] })
    renderWithProviders(<MatchSheetPage />, { route: '/match-sheet?event=other' })

    expect(await screen.findByText('Nie ma takiego wydarzenia.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Przejdź do Kalendarza' })).toHaveAttribute('href', '/calendar')
  })

  it('leaves out the opponent parts for an event without one', async () => {
    stubRoutes({ 'game-plan': { notes: null, tactics: [], boards: [] }, '/api/calendar/events': [event] })
    renderWithProviders(<MatchSheetPage />, { route: '/match-sheet?event=e1' })

    expect(await screen.findByRole('heading', { name: 'Trening przed meczem' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Cały raport' })).not.toBeInTheDocument()
  })
})
