import { Link } from 'react-router-dom'
import { Card } from '../../../components/ui/Card'
import type { CalendarEvent } from '../../../services/calendarApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useEventAvailability } from '../../calendar/hooks/useCalendar'
import { useGamePlan } from '../../game-plan/hooks/useGamePlan'
import { useRoster } from '../../roster/hooks/useRoster'
import { useAllTasks } from '../../tasks/hooks/useTasks'
import { useEventVeto } from '../../veto/hooks/useVeto'

interface AttentionCardProps {
  nextEvent: CalendarEvent | null
  /** The nearest match with a known opponent. */
  nextMatch: CalendarEvent | null
}

interface AttentionItem {
  to: string
  label: string
}

/** Coach/Manager: what still needs a decision or a nudge — approvals, missing answers, a match without plan or veto,
 * and (Manager only, who can grant it) accounts waiting for a role. */
export function AttentionCard({ nextEvent, nextMatch }: AttentionCardProps) {
  const { data: tasks } = useAllTasks()
  const { data: answers } = useEventAvailability(nextEvent?.id ?? '', nextEvent !== null)
  const pending = tasks?.filter((task) => task.status === 'PendingReview').length ?? 0
  // A day declaration already tells whether the member plays, so it counts as an answer.
  const unanswered = answers?.filter((member) => member.status === 'NotSet') ?? []
  const isManager = useAuthStore((state) => state.role === 'Manager')
  const { data: roster } = useRoster(isManager)
  const waiting = isManager ? (roster?.filter((member) => member.role === 'Guest').length ?? 0) : 0

  const items: AttentionItem[] = []
  if (waiting > 0) items.push({ to: '/admin', label: `Konta czekają na rolę: ${waiting}` })
  if (pending > 0) items.push({ to: '/tasks?view=team', label: `Zadania do zatwierdzenia: ${pending}` })
  if (nextEvent && unanswered.length > 0) {
    const names = unanswered.map((member) => member.inGameNickname ?? member.displayName).join(', ')
    items.push({
      to: `/calendar?event=${nextEvent.id}`,
      label: `Brak odpowiedzi na „${nextEvent.title}”: ${names}`,
    })
  }

  return (
    <AttentionList items={items}>{nextMatch && <MatchPreparationRows match={nextMatch} />}</AttentionList>
  )
}

/** Rows for a match that still misses its game plan or veto. */
function MatchPreparationRows({ match }: { match: CalendarEvent }) {
  const { data: plan } = useGamePlan(match.id)
  const { data: veto } = useEventVeto(match.id)
  const hasNoPlan = plan !== undefined && !plan.notes && plan.tactics.length === 0 && plan.boards.length === 0
  const missing = [hasNoPlan && 'planu', veto?.length === 0 && 'veto'].filter(Boolean).join(' i ')

  if (!missing) return null

  return (
    <AttentionRow to={`/calendar?event=${match.id}`} label={`Mecz vs ${match.opponent}: brak ${missing}`} />
  )
}

function AttentionRow({ to, label }: AttentionItem) {
  return (
    <li>
      <Link to={to} className="flex min-h-11 items-center justify-between gap-2 text-sm">
        <span className="min-w-0 break-words">{label}</span>
        <span aria-hidden="true">→</span>
      </Link>
    </li>
  )
}

function AttentionList({ items, children }: { items: AttentionItem[]; children: React.ReactNode }) {
  return (
    // The card disappears by itself when neither the list nor the match rows render anything.
    <Card className="has-[ul:empty]:hidden">
      <h2 className="font-semibold">Wymaga Twojej uwagi</h2>
      <ul>
        {items.map((item) => (
          <AttentionRow key={item.to + item.label} {...item} />
        ))}
        {children}
      </ul>
    </Card>
  )
}
