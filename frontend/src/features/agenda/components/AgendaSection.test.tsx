import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes, writes } from '../../../test/stubRoutes'
import { AgendaSection } from './AgendaSection'

let isStaff = true
vi.mock('../../auth/hooks/useIsCoachOrManager', () => ({ useIsCoachOrManager: () => isStaff }))

const items = [
  { id: 'i1', kind: 'Text', title: 'Rozgrzewka', targetId: null, roundNumber: null, isDone: true },
  { id: 'i2', kind: 'Tactic', title: 'Mirage: A', targetId: 't1', roundNumber: null, isDone: false },
]

describe('AgendaSection', () => {
  beforeEach(() => {
    isStaff = true
  })

  it('counts done items and lets the staff tick one', async () => {
    const fetchMock = stubRoutes({ '/api/agendas': items })
    renderWithProviders(<AgendaSection eventId="e1" title="Trening" />)

    expect(await screen.findByRole('heading', { name: 'Agenda (1/2)' })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('checkbox', { name: 'Mirage: A' }))

    await waitFor(() => expect(writes(fetchMock)[0]?.body).toEqual({ isDone: true }))
  })

  it('is read only for players and links to the tactic', async () => {
    isStaff = false
    stubRoutes({ '/api/agendas': items })
    renderWithProviders(<AgendaSection eventId="e1" title="Trening" />)

    expect(await screen.findByRole('link', { name: 'Otwórz' })).toHaveAttribute(
      'href',
      '/playbook?tab=tactics&tactic=t1',
    )
    expect(screen.queryByRole('checkbox')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Edytuj agendę' })).not.toBeInTheDocument()
  })

  it('opens the grenade of a point by the title it has in the library', async () => {
    stubRoutes({
      '/api/agendas': [
        { id: 'i3', kind: 'Nade', title: 'Ten smoke', targetId: 'n1', roundNumber: null, isDone: false },
      ],
      '/api/nades': [{ id: 'n1', title: 'Smoke CT' }],
    })
    renderWithProviders(<AgendaSection eventId="e1" title="Trening" />)

    await waitFor(() =>
      expect(screen.getByRole('link', { name: 'Otwórz' })).toHaveAttribute(
        'href',
        '/playbook?tab=nades&q=Smoke+CT',
      ),
    )
  })

  it('saves the whole edited list', async () => {
    const fetchMock = stubRoutes({ '/api/agendas': items })
    renderWithProviders(<AgendaSection eventId="e1" title="Trening" />)

    await userEvent.click(await screen.findByRole('button', { name: 'Edytuj agendę' }))
    await userEvent.click(screen.getAllByRole('button', { name: 'Usuń punkt' })[1])
    await userEvent.type(screen.getByRole('textbox', { name: 'Treść punktu' }), 'Retake B')
    await userEvent.click(screen.getByRole('button', { name: '+ Dodaj punkt' }))
    await userEvent.click(screen.getByRole('button', { name: 'Przesuń wyżej' }))
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz agendę' }))

    await waitFor(() => expect(writes(fetchMock)).toHaveLength(1))
    const saved = writes(fetchMock)[0].body.items as { title: string }[]
    expect(saved.map((item) => item.title)).toEqual(['Retake B', 'Rozgrzewka'])
  })
})
