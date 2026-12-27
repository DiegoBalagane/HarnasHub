import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { CalendarEvent } from '../../../services/calendarApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes } from '../../../test/stubRoutes'
import { AttentionCard } from './AttentionCard'

const event = { id: 'e1', title: 'Trening', opponent: 'Rywale' } as CalendarEvent

describe('AttentionCard', () => {
  it('lists approvals, missing answers and a match without a plan or veto', async () => {
    stubRoutes({
      '/api/tasks': [{ id: 't', status: 'PendingReview' }],
      availability: [
        { userId: 'a', displayName: 'Ann', inGameNickname: null, status: 'NotSet' },
        { userId: 'b', displayName: 'Bob', inGameNickname: null, status: 'Available' },
      ],
      'game-plan': { notes: null, tactics: [], boards: [] },
    })

    renderWithProviders(<AttentionCard nextEvent={event} nextMatch={event} />)

    expect(await screen.findByRole('link', { name: /Zadania do zatwierdzenia: 1/ })).toHaveAttribute(
      'href',
      '/tasks?view=team',
    )
    expect(await screen.findByRole('link', { name: /Brak odpowiedzi na „Trening”: Ann/ })).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: /brak planu i veto/ })).toBeInTheDocument()
    expect(screen.queryByText(/Bob/)).not.toBeInTheDocument()
  })

  it('keeps its list empty when nothing is waiting', async () => {
    const fetchMock = stubRoutes({})

    renderWithProviders(<AttentionCard nextEvent={null} nextMatch={null} />)

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(screen.queryByRole('link')).not.toBeInTheDocument()
    expect(screen.getByRole('list')).toBeEmptyDOMElement()
  })
})
