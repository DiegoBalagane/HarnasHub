import { StatusChoice } from '../../../components/ui/StatusChoice'
import type { CalendarEvent } from '../../../services/calendarApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useEventAvailability, useSetAvailability } from '../../calendar/hooks/useCalendar'
import { eventTypeLabels } from '../../calendar/labels'
import { soonLabel } from '../today'

/** Warning shown when an event starts within 48 hours and the current user has neither answered nor declared the day. */
export function EventAnswerAlert({ event }: { event: CalendarEvent }) {
  const userId = useAuthStore((state) => state.userId)
  const soon = soonLabel(event.startsAtUtc, new Date())
  const { data: members } = useEventAvailability(event.id, soon !== null)
  const setAnswer = useSetAvailability(event.id)
  const me = members?.find((member) => member.userId === userId)

  if (soon === null || me?.status !== 'NotSet') return null

  return (
    <section
      aria-label="Czeka na Twoją odpowiedź"
      className="flex flex-col gap-3 rounded-xl border border-warning-500 bg-warning-500/10 p-4"
    >
      <p className="font-semibold text-warning-300">
        {eventTypeLabels[event.type]} {soon}. Dasz radę?
      </p>
      <StatusChoice
        label={`Odpowiedź: ${event.title}`}
        value={null}
        onChange={(status) => setAnswer.mutate(status)}
      />
    </section>
  )
}
