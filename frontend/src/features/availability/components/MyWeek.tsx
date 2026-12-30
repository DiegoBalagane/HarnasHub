import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { toast } from '../../../components/ui/toastStore'
import { availabilityApi, type SetDayAvailabilityPayload } from '../../../services/availabilityApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useSetDayAvailability, useWeekAvailability } from '../hooks/useAvailability'
import { addDaysIso, buildWeekDates, entryFor, parseIsoDate, toIsoDate } from '../weekDates'
import { allAvailable, asLastWeek } from '../weekFill'
import { DayChoice } from './DayChoice'

const dayFormatter = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'numeric' })

/** The current user's next seven days, one row each, with two whole-week shortcuts. */
export function MyWeek() {
  const userId = useAuthStore((state) => state.userId)
  const today = toIsoDate(new Date())
  const { data, isPending, isError } = useWeekAvailability(today)
  const setDay = useSetDayAvailability()
  const queryClient = useQueryClient()
  const [isCopying, setIsCopying] = useState(false)

  if (isPending) return <SectionLoading label="Ładowanie Twojego tygodnia…" />
  if (isError) return <SectionError message="Nie udało się pobrać Twojego tygodnia." />

  const me = data.members.find((member) => member.userId === userId)
  if (!me) return null
  const dates = buildWeekDates(today)

  const saveAll = (payloads: SetDayAvailabilityPayload[]) => payloads.forEach((p) => setDay.mutate(p))

  async function copyLastWeek() {
    if (!me) return
    setIsCopying(true)
    try {
      const start = addDaysIso(today, -7)
      const week = await queryClient.fetchQuery({
        queryKey: ['availability', 'week', start],
        queryFn: () => availabilityApi.getWeek(start),
      })
      const previous = week.members.find((member) => member.userId === userId)
      const payloads = previous ? asLastWeek(me, previous, dates) : []
      if (payloads.length === 0) toast('W zeszłym tygodniu nie ma czego skopiować.')
      saveAll(payloads)
    } catch {
      toast('Nie udało się pobrać zeszłego tygodnia.', { tone: 'error' })
    } finally {
      setIsCopying(false)
    }
  }

  return (
    <Card className="flex flex-col gap-3" aria-labelledby="my-week-title">
      <h2 id="my-week-title" className="text-lg font-semibold">
        Mój tydzień
      </h2>
      <div className="flex flex-wrap gap-2">
        <Button onClick={() => saveAll(allAvailable(me, dates))}>Cały tydzień dostępny</Button>
        <Button variant="secondary" isLoading={isCopying} onClick={() => void copyLastWeek()}>
          Jak w zeszłym tygodniu
        </Button>
      </div>
      <ul className="grid gap-2 lg:grid-cols-2">
        {dates.map((date) => (
          <li key={date} className="flex min-w-0 flex-col gap-1 rounded-lg border border-surface-border p-2">
            <p className="text-sm font-medium first-letter:uppercase">
              {date === today ? 'Dzisiaj' : dayFormatter.format(parseIsoDate(date))}
            </p>
            <DayChoice date={date} entry={entryFor(me, date)} label={`Dostępność ${date}`} size="sm" />
          </li>
        ))}
      </ul>
    </Card>
  )
}
