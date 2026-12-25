import { Link } from 'react-router-dom'
import { Card } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { DayChoice } from '../../availability/components/DayChoice'
import { useWeekAvailability } from '../../availability/hooks/useAvailability'
import { addDaysIso, entryFor, toIsoDate } from '../../availability/weekDates'
import { useAuthStore } from '../../auth/stores/useAuthStore'

/** "Grasz dziś?": the current user's answer for today and tomorrow, one tap each. */
export function TodayAvailability() {
  const userId = useAuthStore((state) => state.userId)
  const today = toIsoDate(new Date())
  const { data, isPending, isError } = useWeekAvailability(today)

  if (isPending) return <SectionLoading label="Ładowanie Twojej dostępności…" />
  if (isError) return <SectionError message="Nie udało się pobrać Twojej dostępności." />

  const me = data.members.find((member) => member.userId === userId)
  if (!me) return null
  const tomorrow = addDaysIso(today, 1)

  return (
    <Card className="flex flex-col gap-2" aria-labelledby="today-title">
      <div className="flex items-center justify-between gap-2">
        <h2 id="today-title" className="text-lg font-semibold">
          Grasz dziś?
        </h2>
        <Link
          to="/calendar?tab=availability"
          className="inline-flex min-h-11 items-center text-sm text-text-muted underline"
        >
          Cały tydzień
        </Link>
      </div>
      <DayChoice date={today} entry={entryFor(me, today)} label="Dostępność na dziś" />
      <p className="text-sm text-text-muted">Jutro</p>
      <DayChoice date={tomorrow} entry={entryFor(me, tomorrow)} label="Dostępność na jutro" size="sm" />
    </Card>
  )
}
