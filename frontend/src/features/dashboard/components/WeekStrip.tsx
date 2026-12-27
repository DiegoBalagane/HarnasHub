import { Link } from 'react-router-dom'
import { computeDaySummary } from '../../availability/daySummary'
import { useWeekAvailability } from '../../availability/hooks/useAvailability'
import { buildWeekDates, parseIsoDate, toIsoDate, weekdayLabelFor } from '../../availability/weekDates'

/** The team's next seven days at a glance (available / whole squad, as the squad card counts), on wide screens. */
export function WeekStrip() {
  const today = toIsoDate(new Date())
  const { data } = useWeekAvailability(today)

  if (!data) return null

  return (
    <Link
      to="/calendar?tab=availability"
      aria-label="Tydzień drużyny"
      className="hidden grid-cols-7 gap-1 lg:grid"
    >
      {buildWeekDates(today).map((date) => {
        const { main, rest } = computeDaySummary(data.members, date)
        return (
          <span key={date} className="flex flex-col items-center rounded-lg bg-surface-raised py-2 text-xs">
            <span className="text-text-muted">
              {weekdayLabelFor(date)} {parseIsoDate(date).getDate()}
            </span>
            <span className="text-sm font-semibold">
              {main.availableCount + rest.availableCount}/{main.totalCount + rest.totalCount}
            </span>
          </span>
        )
      })}
    </Link>
  )
}
