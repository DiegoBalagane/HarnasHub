import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { TASK_LIMITS } from '../../../constants'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { AssignTaskForm } from './AssignTaskForm'

const reason = 'Tytuł może mieć maksymalnie 150 znaków.'

/** Answers the reads with one player and rejects every save the way the API rejects an invalid task. */
function mockRejectedSave() {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
      if (init?.method === 'POST') {
        return new Response(JSON.stringify({ detail: reason, title: reason }), { status: 400 })
      }

      const roster = [{ id: 'p1', displayName: 'Zenon', inGameNickname: null }]
      return new Response(JSON.stringify(String(input).includes('roster') ? roster : []), { status: 200 })
    }),
  )
}

describe('AssignTaskForm', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('starts from the given texts and offers no guests', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request) => {
        const roster = [
          { id: 'p1', displayName: 'Zenon', inGameNickname: null, role: 'Player' },
          { id: 'g', displayName: 'Gość', inGameNickname: null, role: 'Guest' },
        ]
        return new Response(JSON.stringify(String(input).includes('roster') ? roster : []), { status: 200 })
      }),
    )

    renderWithProviders(<AssignTaskForm initialTitle="Force buye" initialDescription="Ćwiczymy." />)

    expect(screen.getByLabelText('Tytuł zadania')).toHaveValue('Force buye')
    expect(screen.getByDisplayValue('Ćwiczymy.')).toBeInTheDocument()
    expect(await screen.findByRole('checkbox', { name: 'Zenon' })).toBeInTheDocument()
    expect(screen.queryByRole('checkbox', { name: 'Gość' })).not.toBeInTheDocument()
  })

  it('offers a coach only when they play in the main five', async () => {
    const roster = [
      {
        id: 'c',
        displayName: 'Trener',
        inGameNickname: null,
        role: 'Player',
        isCoach: true,
        rosterSlot: null,
      },
      {
        id: 'g',
        displayName: 'Grający',
        inGameNickname: null,
        role: 'Player',
        isCoach: true,
        rosterSlot: 'Main',
      },
    ]
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: string | URL | Request) => {
        return new Response(JSON.stringify(String(input).includes('roster') ? roster : []), { status: 200 })
      }),
    )

    renderWithProviders(<AssignTaskForm />)

    expect(await screen.findByRole('checkbox', { name: 'Grający' })).toBeInTheDocument()
    expect(screen.queryByRole('checkbox', { name: 'Trener' })).not.toBeInTheDocument()
  })

  it('limits the title to what the server accepts', () => {
    mockRejectedSave()

    renderWithProviders(<AssignTaskForm />)

    expect(screen.getByLabelText('Tytuł zadania')).toHaveAttribute(
      'maxlength',
      String(TASK_LIMITS.titleMaxLength),
    )
  })

  it('shows the reason the server gave for rejecting the task', async () => {
    mockRejectedSave()
    const user = userEvent.setup()

    renderWithProviders(<AssignTaskForm />)
    await user.type(screen.getByLabelText('Tytuł zadania'), 'Obejrzyj demkę')
    await user.click(await screen.findByLabelText('Zenon'))
    await user.click(screen.getByRole('button', { name: 'Przydziel zadanie' }))

    expect(await screen.findByText(reason)).toBeInTheDocument()
  })
})
