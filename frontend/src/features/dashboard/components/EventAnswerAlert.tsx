import { StatusChoice } from '../../../components/ui/StatusChoice'
import type { CalendarEvent } from '../../../services/calendarApi'
import { useSetAvailability } from '../../calendar/hooks/useCalendar'
import { eventTypeLabels } from '../../calendar/labels'

/** Warning asking for an answer to an event that starts soon, see `useEventNeedsAnswer`. */
export function EventAnswerAlert({ event, soon }: { event: CalendarEvent; soon: string }) {
  const setAnswer = useSetAvailability(event.id)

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
