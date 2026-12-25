import { Link } from 'react-router-dom'
import { variantClasses, buttonBase } from '../../../components/ui/buttonStyles'
import { Card } from '../../../components/ui/Card'
import type { CalendarEvent } from '../../../services/calendarApi'
import { eventTypeLabels } from '../../calendar/labels'
import { opponentProfilePath, opponentReportPath } from '../../opponents/paths'
import { classifyValue } from '../../team-info/entryValue'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', {
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
})
const linkClass = 'inline-flex min-h-11 items-center text-sm text-text-muted underline'

/** The connect action hidden in an event's link or place, when there is one. */
function connectHref(event: CalendarEvent): string | null {
  for (const value of [event.url, event.location]) {
    if (!value) continue
    const kind = classifyValue(value)
    if (kind.type === 'connect') return kind.href
  }
  return null
}

/** The nearest event with its "Połącz" button and, for a match, the preparation links. */
export function NextEventCard({ event }: { event: CalendarEvent }) {
  const href = connectHref(event)
  const external = event.url?.startsWith('http') ? event.url : null

  return (
    <Card className="flex flex-col gap-1">
      <div className="flex items-center gap-3">
        <Link to={`/calendar?event=${event.id}`} className="min-w-0 flex-1">
          <span className="block text-sm text-text-muted">Najbliższe</span>
          <span className="block truncate font-semibold">{event.title}</span>
          <span className="block truncate text-sm text-text-muted">
            {eventTypeLabels[event.type]} · {dateFormatter.format(new Date(event.startsAtUtc))}
          </span>
        </Link>
        {(href ?? external) && (
          <a
            href={href ?? external!}
            {...(href ? {} : { target: '_blank', rel: 'noopener noreferrer' })}
            className={`${buttonBase} ${variantClasses.primary} min-h-11 shrink-0 px-4 text-sm`}
          >
            {href ? 'Połącz' : 'Otwórz link'}
          </a>
        )}
      </div>
      {event.opponent && (
        <p className="flex flex-wrap gap-x-4">
          <Link to={`/calendar?event=${event.id}`} className={linkClass}>
            Plan meczu i veto
          </Link>
          <Link to={opponentProfilePath(event.opponent)} className={linkClass}>
            Rywal: {event.opponent}
          </Link>
          <Link to={opponentReportPath(event.opponent)} className={linkClass}>
            Raport rywala
          </Link>
        </p>
      )}
    </Card>
  )
}
