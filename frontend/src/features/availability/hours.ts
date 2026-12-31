import type { DayEntry, SetDayAvailabilityPayload } from '../../services/availabilityApi'
import { toShortTime } from './weekDates'

export interface HourRange {
  /** HH:mm */
  from: string
  /** HH:mm */
  to: string
}

/** What "Dostępny" means for a day: the whole day or a range of hours. */
export type Hours = HourRange | 'fullDay'

/** The answer for a day: hours when available, `off` otherwise. */
export type DayAnswer = Hours | 'off'

export const presetRanges: readonly HourRange[] = [
  { from: '18:00', to: '22:00' },
  { from: '19:00', to: '23:00' },
]

const storageKey = 'harnashub.availability.hours'

const isTime = (value: unknown): value is string => typeof value === 'string' && /^\d{2}:\d{2}$/.test(value)

/** The range the user saved last on this device, or the first preset. */
export function rememberedRange(): HourRange {
  try {
    const stored = JSON.parse(localStorage.getItem(storageKey) ?? 'null') as Partial<HourRange> | null
    if (stored && isTime(stored.from) && isTime(stored.to)) return { from: stored.from, to: stored.to }
  } catch {
    // Storage is blocked or holds garbage: the preset is good enough.
  }
  return presetRanges[0]
}

export function rememberRange({ from, to }: HourRange): void {
  try {
    localStorage.setItem(storageKey, JSON.stringify({ from, to }))
  } catch {
    // Only a convenience.
  }
}

export const sameRange = (left: HourRange, right: HourRange) =>
  left.from === right.from && left.to === right.to

/** The presets, preceded by the remembered range when it is not one of them. */
export function quickRanges(): HourRange[] {
  const last = rememberedRange()
  return presetRanges.some((preset) => sameRange(preset, last)) ? [...presetRanges] : [last, ...presetRanges]
}

/** The hours of a day saved as available, or null when it is off, on vacation or unanswered. */
export function savedHours(entry: DayEntry | undefined): Hours | null {
  if (!entry || entry.isVacation) return null
  if (entry.status === 'Available') return 'fullDay'
  const from = toShortTime(entry.from)
  const to = toShortTime(entry.to)
  return entry.status === 'PartiallyAvailable' && from !== null && to !== null ? { from, to } : null
}

/** The save request for one day. */
export function dayPayload(date: string, answer: DayAnswer, note: string | null): SetDayAvailabilityPayload {
  const range = typeof answer === 'object' ? answer : null
  return {
    date,
    status: answer === 'off' ? 'Off' : range ? 'PartiallyAvailable' : 'Available',
    availableFromLocal: range?.from ?? null,
    availableToLocal: range?.to ?? null,
    note,
  }
}
