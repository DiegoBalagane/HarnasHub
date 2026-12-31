import type { MemberWeek, SetDayAvailabilityPayload } from '../../services/availabilityApi'
import { entryFor } from './weekDates'

/** Saves needed to mark every given day "available all day" (vacations and days already so are skipped). */
export function allAvailable(member: MemberWeek, dates: string[]): SetDayAvailabilityPayload[] {
  return dates.flatMap((date) => {
    const entry = entryFor(member, date)
    if (!entry || entry.isVacation || entry.status === 'Available') return []
    return [{ date, status: 'Available', availableFromLocal: null, availableToLocal: null, note: entry.note }]
  })
}
