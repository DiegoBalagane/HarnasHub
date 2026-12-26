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
