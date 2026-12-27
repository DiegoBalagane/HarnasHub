import type { CreateEventPayload, Weekday } from '../../services/calendarApi'

/** A weekly series as picked in the form; `days` uses JavaScript numbering (0 = Sunday), empty = a single event. */
export interface RepeatSettings {
  days: number[]
  weeks: number
}

export const noRepeat: RepeatSettings = { days: [], weeks: 8 }

export const repeatDays = [
  { day: 1, label: 'Pn' },
  { day: 2, label: 'Wt' },
  { day: 3, label: 'Śr' },
  { day: 4, label: 'Cz' },
  { day: 5, label: 'Pt' },
  { day: 6, label: 'So' },
  { day: 0, label: 'Nd' },
]

const weekdays: Weekday[] = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']

/** The request fields of a series; nothing for a single event. */
export function repeatPayload({
  days,
  weeks,
}: RepeatSettings): Pick<CreateEventPayload, 'repeatOn' | 'repeatWeeks'> {
  if (days.length === 0) return {}
  return { repeatOn: days.map((day) => weekdays[day]), repeatWeeks: weeks }
}
