import { API_ENDPOINTS } from '../../constants'
import type { CalendarFeedToken } from '../../services/calendarApi'

/** The absolute subscription address a calendar app fetches. */
export function calendarFeedUrl(origin: string, { userId, token }: CalendarFeedToken): string {
  const query = new URLSearchParams({ user: userId, token })
  return new URL(`${API_ENDPOINTS.calendar.feed}?${query}`, origin).toString()
}
