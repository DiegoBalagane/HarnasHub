import type { MemberWeek, SetDayAvailabilityPayload } from '../../services/availabilityApi'
import { addDaysIso, entryFor, toShortTime } from './weekDates'

/** Saves needed to mark every day of the window "available" (vacations and days already so are skipped). */
export function allAvailable(member: MemberWeek, dates: string[]): SetDayAvailabilityPayload[] {
  return dates.flatMap((date) => {
    const entry = entryFor(member, date)
    if (!entry || entry.isVacation || entry.status === 'Available') return []
    return [{ date, status: 'Available', availableFromLocal: null, availableToLocal: null, note: entry.note }]
  })
}

/** Saves copying the previous week onto the window, weekday by weekday; undeclared and vacation days are left alone. */
export function asLastWeek(
  current: MemberWeek,
  previous: MemberWeek,
  dates: string[],
): SetDayAvailabilityPayload[] {
  return dates.flatMap((date) => {
    const source = entryFor(previous, addDaysIso(date, -7))
    if (!source || source.isVacation || source.status === 'NotSet') return []
    if (entryFor(current, date)?.isVacation) return []
    return [
      {
        date,
        status: source.status,
        availableFromLocal: toShortTime(source.from),
        availableToLocal: toShortTime(source.to),
        note: source.note,
      },
    ]
  })
}
