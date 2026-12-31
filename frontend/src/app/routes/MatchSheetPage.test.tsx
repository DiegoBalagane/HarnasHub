import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes } from '../../test/stubRoutes'
import { MatchSheetPage } from './MatchSheetPage'

const event = { id: 'e1', title: 'Trening przed meczem', startsAtUtc: '2026-12-30T18:00:00Z', opponent: null }
const receipts = { isReadByMe: false, read: [], unread: [] }

describe('MatchSheetPage', () => {
  it('says when the event does not exist', async () => {
    stubRoutes({ '/api/calendar/events': [event] })
    renderWithProviders(<MatchSheetPage />, { route: '/match-sheet?event=other' })

    expect(await screen.findByText('Nie ma takiego wydarzenia.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Przejdź do Kalendarza' })).toHaveAttribute('href', '/calendar')
  })

  it('leads to my tasks on each map picked in the veto', async () => {
    stubRoutes({
      'game-plan': { notes: null, tactics: [{ id: 't1', name: 'A', mapName: 'Nuke' }], boards: [] },
      '/api/veto/events': [
        { order: 1, actor: 'Us', action: 'Ban', mapName: 'Dust2' },
        { order: 2, actor: 'Us', action: 'Pick', mapName: 'Mirage' },
        { order: 3, actor: 'Us', action: 'Decider', mapName: 'Inferno' },
      ],
      '/api/calendar/events': [{ ...event, opponent: 'Rywale' }],
      '/api/opponents/report': { insights: [] },
      '/api/read-receipts': receipts,
    })
    renderWithProviders(<MatchSheetPage />, { route: '/match-sheet?event=e1' })

    expect(await screen.findByRole('link', { name: 'Mirage' })).toHaveAttribute(
      'href',
      '/playbook?tab=overview&map=Mirage',
    )
    expect(screen.getByRole('link', { name: 'Inferno' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Dust2' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Nuke' })).not.toBeInTheDocument()
  })

  it('takes the maps of the planned tactics when there is no veto', async () => {
    stubRoutes({
      'game-plan': {
        notes: null,
        tactics: [{ id: 't1', name: 'A', mapName: 'Nuke', side: 'T', economy: 'Eco' }],
        boards: [],
      },
      '/api/calendar/events': [event],
      '/api/read-receipts': receipts,
    })
    renderWithProviders(<MatchSheetPage />, { route: '/match-sheet?event=e1' })

    expect(await screen.findByRole('link', { name: 'Nuke' })).toHaveAttribute(
      'href',
      '/playbook?tab=overview&map=Nuke',
    )
  })

  it('leaves out the opponent parts for an event without one', async () => {
    stubRoutes({ 'game-plan': { notes: null, tactics: [], boards: [] }, '/api/calendar/events': [event] })
    renderWithProviders(<MatchSheetPage />, { route: '/match-sheet?event=e1' })

    expect(await screen.findByRole('heading', { name: 'Trening przed meczem' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Cały raport' })).not.toBeInTheDocument()
  })
})
