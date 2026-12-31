import { Link } from 'react-router-dom'
import { Card } from '../../components/ui/Card'
import type { CalendarEvent } from '../../services/calendarApi'
import { GamePlanSection } from '../game-plan/components/GamePlanSection'
import { MapTasksCard } from './MapTasksCard'
import { useOpponentReport } from '../opponentReport/hooks/useOpponentReport'
import { opponentReportPath } from '../opponents/paths'
import { EventVetoSection } from '../veto/components/EventVetoSection'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'full', timeStyle: 'short' })

/** Conclusions about the opponent shown on the sheet; the rest is in the report. */
const sheetInsights = 3

/** One match on one screen: when, veto, the plan with its tactics and the top conclusions about the opponent. */
export function MatchSheet({ event }: { event: CalendarEvent }) {
  return (
    <div className="flex w-full max-w-2xl flex-col gap-3">
      <Card>
        <h2 className="font-semibold break-words">{event.title}</h2>
        <p className="text-sm text-text-muted">{dateFormatter.format(new Date(event.startsAtUtc))}</p>
        {event.location && <p className="text-sm break-words text-text-muted">{event.location}</p>}
      </Card>
      {event.opponent && <EventVetoSection eventId={event.id} opponent={event.opponent} />}
      <MapTasksCard eventId={event.id} opponent={event.opponent} />
      <GamePlanSection eventId={event.id} title={event.title} />
      {event.opponent && <OpponentNotes opponent={event.opponent} />}
    </div>
  )
}

function OpponentNotes({ opponent }: { opponent: string }) {
  const { data: report } = useOpponentReport(opponent)
  const insights = report?.insights.slice(0, sheetInsights) ?? []

  return (
    <Card>
      <h2 className="font-semibold break-words">Rywal: {opponent}</h2>
      {insights.length > 0 && (
        <ul className="list-disc pl-5 text-sm">
          {insights.map((insight) => (
            <li key={insight.text}>{insight.text}</li>
          ))}
        </ul>
      )}
      {report && insights.length === 0 && (
        <p className="text-sm text-text-muted">Brak wniosków o tym rywalu.</p>
      )}
      <Link to={opponentReportPath(opponent)} className="inline-flex min-h-11 items-center text-sm underline">
        Cały raport
      </Link>
    </Card>
  )
}
