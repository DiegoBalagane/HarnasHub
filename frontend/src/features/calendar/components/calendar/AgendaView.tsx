import { memo, useMemo } from 'react'
import { EmptyState } from '../../../../components/ui/EmptyState'
import type { CalendarEvent } from '../../../../services/calendarApi'
import { addDaysIso, parseIsoDate } from '../../../availability/weekDates'
import { groupEventsByDate } from '../../calendarGrid'
import { eventTypeColors, eventTypeLabels } from '../../labels'
import { EventChip } from './EventChip'
import { useIsCoachOrManager } from '../../../auth/hooks/useIsCoachOrManager'

const dayFormatter = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'long' })

interface AgendaViewProps {
  anchorIso: string
  todayIso: string
  events: readonly CalendarEvent[]
  onSelectEvent: (eventId: string) => void
}

/** How far the current month's agenda looks ahead, so the last days of a month still show what is next. */
const lookAheadDays = 30

/** Vertical list of event days, best for phones: the next 30 days in the current month, otherwise the chosen month. */
export const AgendaView = memo(function AgendaView({
  anchorIso,
  todayIso,
  events,
  onSelectEvent,
}: AgendaViewProps) {
  const canManage = useIsCoachOrManager()
  const days = useMemo(() => {
    const month = anchorIso.slice(0, 7)
    const isCurrent = todayIso.startsWith(month)
    const last = addDaysIso(todayIso, lookAheadDays)

    return [...groupEventsByDate(events)]
      .filter(([date]) => (isCurrent ? date >= todayIso && date <= last : date.startsWith(month)))
      .sort(([left], [right]) => left.localeCompare(right))
  }, [anchorIso, todayIso, events])

  if (days.length === 0) {
    return (
      <EmptyState
        icon="calendar"
        title="Brak wydarzeń w tym okresie."
        description={
          canManage
            ? 'Dodaj trening lub mecz przyciskiem „+ Dodaj wydarzenie”.'
            : 'Treningi i mecze dodaje trener lub manager.'
        }
      />
    )
  }

  return (
    <ul className="flex flex-col gap-4">
      {days.map(([date, dayEvents]) => (
        <li key={date} className="flex flex-col gap-1.5">
          <h3
            className={`text-xs font-medium first-letter:uppercase ${date === todayIso ? 'text-primary-400' : 'text-text-muted'}`}
          >
            {date === todayIso ? 'Dziś · ' : ''}
            {dayFormatter.format(parseIsoDate(date))}
          </h3>
          {dayEvents.map((event) => (
            <EventChip
              key={event.id}
              event={event}
              onSelect={onSelectEvent}
              className="py-2 text-sm"
              detail={
                <>
                  <span className={eventTypeColors[event.type]}>{eventTypeLabels[event.type]}</span>
                  {event.location ? ` · ${event.location}` : ''}
                </>
              }
            />
          ))}
        </li>
      ))}
    </ul>
  )
})
