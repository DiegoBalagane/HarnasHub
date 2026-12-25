import type { CalendarEvent } from '../../../services/calendarApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useEventAvailability } from '../../calendar/hooks/useCalendar'
import { soonLabel } from '../today'

/** "za 5 godzin" while the event starts within 48 hours and the current user has not answered it, else null. */
export function useEventNeedsAnswer(event: CalendarEvent | null): string | null {
  const userId = useAuthStore((state) => state.userId)
  const soon = event ? soonLabel(event.startsAtUtc, new Date()) : null
  const { data: members } = useEventAvailability(event?.id ?? '', soon !== null)
  const me = members?.find((member) => member.userId === userId)

  return me?.status === 'NotSet' ? soon : null
}
