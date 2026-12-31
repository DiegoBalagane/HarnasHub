import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { useToastStore } from '../../../components/ui/toastStore'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useWeekAvailability } from '../hooks/useAvailability'
import { entryFor } from '../weekDates'
import { DayChoice } from './DayChoice'

const date = '2026-10-07'
const week = {
  members: [
    {
      userId: 'me',
      days: [{ date, status: 'Available', from: null, to: null, isVacation: false, note: null }],
    },
  ],
}

function Harness() {
  const { data } = useWeekAvailability(date)
  return data ? <DayChoice date={date} entry={entryFor(data.members[0], date)} label="Dzień" /> : null
}

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })

describe('DayChoice', () => {
  afterEach(() => {
    useToastStore.setState({ toasts: [] })
    useAuthStore.setState({ userId: null })
  })

  it('shows the answer before the server replies and restores the old one when saving fails', async () => {
    useAuthStore.setState({ userId: 'me' })
    let answer: (response: Response) => void = () => {}
    vi.stubGlobal(
      'fetch',
      vi.fn((_url: unknown, init?: RequestInit) =>
        init?.method === 'POST'
          ? new Promise<Response>((resolve) => (answer = resolve))
          : Promise.resolve(json(week)),
      ),
    )
    renderWithProviders(<Harness />)

    const off = await screen.findByRole('radio', { name: 'Niedostępny' })
    await userEvent.click(off)
    await waitFor(() => expect(off).toBeChecked())

    answer(json({ title: 'boom' }, 500))

    await waitFor(() => expect(screen.getByRole('radio', { name: 'Dostępny' })).toBeChecked())
    expect(useToastStore.getState().toasts.at(-1)?.tone).toBe('error')
  })

  it('keeps the last of two quick answers when the first one fails', async () => {
    useAuthStore.setState({ userId: 'me' })
    const pending: ((response: Response) => void)[] = []
    let saved = 'Available'
    vi.stubGlobal(
      'fetch',
      vi.fn((_url: unknown, init?: RequestInit) => {
        if (init?.method === 'POST') return new Promise<Response>((resolve) => pending.push(resolve))
        const day = { ...week.members[0].days[0], status: saved }
        return Promise.resolve(json({ members: [{ userId: 'me', days: [day] }] }))
      }),
    )
    renderWithProviders(<Harness />)

    await userEvent.click(await screen.findByRole('radio', { name: 'Niedostępny' }))
    await userEvent.click(screen.getByRole('radio', { name: 'Dostępny' }))
    await userEvent.click(screen.getByRole('button', { name: '18–22' }))
    await waitFor(() => expect(pending).toHaveLength(1))
    pending[0](json({ title: 'boom' }, 500))
    await waitFor(() => expect(pending).toHaveLength(2))
    expect(screen.getByRole('radio', { name: 'Dostępny' })).toBeChecked()

    saved = 'PartiallyAvailable'
    pending[1](json({}))

    await waitFor(() => expect(screen.getByRole('radio', { name: 'Dostępny' })).toBeChecked())
  })

  it('saves "Dostępny" only with hours or the whole day', async () => {
    useAuthStore.setState({ userId: 'me' })
    const posts: unknown[] = []
    vi.stubGlobal(
      'fetch',
      vi.fn((_url: unknown, init?: RequestInit) => {
        if (init?.method === 'POST') {
          posts.push(JSON.parse(String(init.body)))
          return Promise.resolve(json({}))
        }
        const day = { ...week.members[0].days[0], status: 'NotSet' }
        return Promise.resolve(json({ members: [{ userId: 'me', days: [day] }] }))
      }),
    )
    renderWithProviders(<Harness />)

    await userEvent.click(await screen.findByRole('radio', { name: 'Dostępny' }))
    expect(screen.getByRole('status')).toHaveTextContent('Niezapisane')
    await userEvent.click(screen.getByRole('button', { name: 'Anuluj' }))
    expect(screen.queryByRole('checkbox', { name: 'Cały dzień' })).not.toBeInTheDocument()
    expect(posts).toHaveLength(0)

    await userEvent.click(screen.getByRole('radio', { name: 'Dostępny' }))
    await userEvent.click(screen.getByRole('checkbox', { name: 'Cały dzień' }))

    await waitFor(() => expect(posts).toHaveLength(1))
    expect(posts[0]).toMatchObject({ status: 'Available', availableFromLocal: null })
  })

  it('opens the note field only on request and shows a saved note as text', async () => {
    useAuthStore.setState({ userId: 'me' })
    let note: string | null = null
    vi.stubGlobal(
      'fetch',
      vi.fn((_url: unknown, init?: RequestInit) => {
        if (init?.method === 'POST') {
          note = (JSON.parse(String(init.body)) as { note: string | null }).note
          return Promise.resolve(json({}))
        }
        const day = { ...week.members[0].days[0], note }
        return Promise.resolve(json({ members: [{ userId: 'me', days: [day] }] }))
      }),
    )
    renderWithProviders(<Harness />)

    const add = await screen.findByRole('button', { name: 'Dodaj notatkę' })
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument()

    await userEvent.click(add)
    await userEvent.type(screen.getByRole('textbox', { name: 'Notatka' }), 'Będę po 21')
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz' }))

    expect(await screen.findByText('Będę po 21')).toBeInTheDocument()
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument()
  })
})
