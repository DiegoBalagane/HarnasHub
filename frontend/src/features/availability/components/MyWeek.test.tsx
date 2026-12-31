import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { makeMember, testToday } from '../availabilityTestData'
import { MyWeek } from './MyWeek'

const mutate = vi.hoisted(() => vi.fn())

vi.mock('../hooks/useAvailability', () => ({
  useWeekAvailability: (start: string) => ({
    data: { members: [makeMember('me', 'Ja', { start })] },
    isPending: false,
    isError: false,
  }),
  useSetDayAvailability: () => ({ mutate }),
}))

// testToday is Wednesday 2026-10-07, so this week is 05.10–11.10.
describe('MyWeek', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date(`${testToday}T12:00:00`))
    useAuthStore.setState({ userId: 'me' })
    mutate.mockReset()
  })
  afterEach(() => {
    vi.useRealTimers()
    localStorage.clear()
  })

  it('shows Monday to Sunday and locks the days that passed', () => {
    renderWithProviders(<MyWeek />)

    expect(screen.getAllByRole('listitem')).toHaveLength(7)
    const monday = screen.getByRole('radiogroup', { name: 'Dostępność 2026-10-05' })
    expect(within(monday).getByRole('radio', { name: 'Dostępny' })).toBeDisabled()
    expect(
      screen.getAllByRole('checkbox', { name: /^Zaznacz/ }).filter((box) => !box.matches(':disabled')),
    ).toHaveLength(5)
  })

  it('fills the whole next week with the same hours in one go', async () => {
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime })
    renderWithProviders(<MyWeek />)

    await user.click(screen.getByRole('radio', { name: 'Następny' }))
    await user.click(screen.getByRole('button', { name: 'Wszystkie' }))
    await user.click(screen.getByRole('button', { name: '18–22' }))

    expect(mutate.mock.calls.map(([payload]) => payload.date)).toEqual([
      '2026-10-12',
      '2026-10-13',
      '2026-10-14',
      '2026-10-15',
      '2026-10-16',
      '2026-10-17',
      '2026-10-18',
    ])
    expect(mutate.mock.calls[0][0]).toMatchObject({
      status: 'PartiallyAvailable',
      availableFromLocal: '18:00',
    })
  })

  it('gives the ticked days one answer and then clears the selection', async () => {
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime })
    renderWithProviders(<MyWeek />)
    const free = () =>
      screen.getAllByRole('checkbox', { name: /^Zaznacz/ }).filter((box) => !box.matches(':disabled'))
    const selection = () => screen.getByRole('region', { name: 'Zaznaczone dni' })

    await user.click(free()[0])
    await user.click(free()[2])
    await user.click(within(selection()).getByRole('button', { name: 'Niedostępny' }))

    expect(mutate.mock.calls.map(([payload]) => [payload.date, payload.status])).toEqual([
      ['2026-10-07', 'Off'],
      ['2026-10-09', 'Off'],
    ])
    expect(screen.queryByRole('region', { name: 'Zaznaczone dni' })).not.toBeInTheDocument()

    mutate.mockReset()
    await user.click(free()[1])
    await user.click(within(selection()).getByRole('checkbox', { name: 'Cały dzień' }))

    expect(mutate.mock.calls.map(([payload]) => [payload.date, payload.status])).toEqual([
      ['2026-10-08', 'Available'],
    ])
  })

  it('saves nothing for one day until hours are picked', async () => {
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime })
    renderWithProviders(<MyWeek />)

    const thursday = screen.getByRole('radiogroup', { name: 'Dostępność 2026-10-08' })
    await user.click(within(thursday).getByRole('radio', { name: 'Dostępny' }))

    expect(mutate).not.toHaveBeenCalled()
    await user.click(screen.getByRole('button', { name: '19–23' }))
    expect(mutate).toHaveBeenCalledTimes(1)
  })
})
