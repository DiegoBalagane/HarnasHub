import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { MemberWeek, SetDayAvailabilityPayload } from '../../../services/availabilityApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { chipSelection, eligibleBulkDays, type BulkChip } from '../bulkDays'
import { useSetDayAvailability, useWeekAvailability } from '../hooks/useAvailability'
import { dayPayload, type DayAnswer } from '../hours'
import { addDaysIso, buildWeekDates, entryFor, mondayOf, parseIsoDate, toIsoDate } from '../weekDates'
import { allAvailable } from '../weekFill'
import { pillView, type PillKind } from '../weekModel'
import { BulkAnswer } from './BulkAnswer'
import { DayChoice } from './DayChoice'

const dayFormatter = new Intl.DateTimeFormat('pl-PL', { weekday: 'short', day: '2-digit', month: '2-digit' })

const weekOptions = [
  { id: 'current', label: 'Ten tydzień' },
  { id: 'next', label: 'Następny' },
] as const

const chips: { id: BulkChip; label: string }[] = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'workdays', label: 'Robocze' },
  { id: 'weekend', label: 'Weekend' },
]

const answerTone: Record<PillKind, string> = {
  available: 'text-success-300',
  partial: 'text-warning-300',
  vacation: 'text-status-vacation',
  off: 'text-text-muted',
  none: 'text-text-subtle',
}

/** The current user's Monday-to-Sunday week, this one or the next: one row per day, plus one answer for many days. */
export function MyWeek() {
  const userId = useAuthStore((state) => state.userId)
  const today = toIsoDate(new Date())
  const [week, setWeek] = useState<'current' | 'next'>('current')
  const start = addDaysIso(mondayOf(today), week === 'next' ? 7 : 0)
  const { data, isPending, isError } = useWeekAvailability(start)

  const me = data?.members.find((member) => member.userId === userId)
  if (data && !me) return null

  return (
    <Card className="flex flex-col gap-3" aria-labelledby="my-week-title">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="my-week-title" className="text-lg font-semibold">
          Mój tydzień
        </h2>
        <SegmentedControl label="Który tydzień" options={weekOptions} value={week} onChange={setWeek} />
      </div>
      {isPending && <SectionLoading label="Ładowanie Twojego tygodnia…" />}
      {isError && <SectionError message="Nie udało się pobrać Twojego tygodnia." />}
      {/* Keyed by week, so the selection and open hours never carry over to another week. */}
      {me && <WeekRows key={start} me={me} dates={buildWeekDates(start)} today={today} />}
    </Card>
  )
}

function WeekRows({ me, dates, today }: { me: MemberWeek; dates: string[]; today: string }) {
  const setDay = useSetDayAvailability()
  const [selected, setSelected] = useState<string[]>([])
  const eligible = eligibleBulkDays(me, dates, today)
  const picked = eligible.filter((date) => selected.includes(date))

  const saveAll = (payloads: SetDayAvailabilityPayload[]) => payloads.forEach((p) => setDay.mutate(p))

  function answerPicked(answer: DayAnswer) {
    saveAll(picked.map((date) => dayPayload(date, answer, entryFor(me, date)?.note ?? null)))
    setSelected([])
  }

  return (
    <>
      <Button disabled={eligible.length === 0} onClick={() => saveAll(allAvailable(me, eligible))}>
        Cały tydzień dostępny
      </Button>

      <div
        role="group"
        aria-label="Zaznacz dni"
        className="grid grid-cols-[auto_1fr_1fr_1fr] items-center gap-2"
      >
        <span aria-hidden className="text-sm text-text-muted">
          Zaznacz:
        </span>
        {chips.map((chip) => (
          <Button
            key={chip.id}
            size="sm"
            variant="ghost"
            className="whitespace-nowrap"
            disabled={eligible.length === 0}
            onClick={() => setSelected(chipSelection(chip.id, eligible))}
          >
            {chip.label}
          </Button>
        ))}
      </div>

      <ul className="flex flex-col divide-y divide-surface-border">
        {dates.map((date) => {
          const entry = entryFor(me, date)
          const view = pillView(entry)
          const name = dayFormatter.format(parseIsoDate(date))
          const isPast = date < today

          return (
            <li
              key={date}
              className={`flex min-w-0 flex-col gap-1 py-2 sm:flex-row sm:items-start sm:gap-3 ${isPast ? 'opacity-60' : ''}`}
            >
              <label className="flex min-h-11 shrink-0 items-center gap-2 text-sm sm:w-60">
                <input
                  type="checkbox"
                  aria-label={`Zaznacz ${name}`}
                  className="h-5 w-5 shrink-0 accent-primary-500"
                  disabled={!eligible.includes(date)}
                  checked={picked.includes(date)}
                  onChange={(event) =>
                    setSelected(
                      event.target.checked ? [...picked, date] : picked.filter((value) => value !== date),
                    )
                  }
                />
                <span className={`w-24 shrink-0 font-medium ${date === today ? 'text-primary-300' : ''}`}>
                  {name}
                </span>
                <span className={`ml-auto truncate whitespace-nowrap sm:ml-0 ${answerTone[view.kind]}`}>
                  {view.kind === 'none' ? view.label : view.text}
                </span>
              </label>
              <div className="min-w-0 flex-1">
                <DayChoice
                  date={date}
                  entry={entry}
                  label={`Dostępność ${date}`}
                  size="sm"
                  compact
                  disabled={isPast}
                />
              </div>
            </li>
          )
        })}
      </ul>

      {picked.length > 0 && (
        <section
          aria-label="Zaznaczone dni"
          className="sticky bottom-(--bottom-offset) z-20 flex max-h-[60dvh] flex-col gap-2 overflow-y-auto rounded-xl border border-primary-500 bg-surface-card p-3 shadow-layer lg:bottom-2"
        >
          <div className="flex items-center justify-between gap-2">
            <p className="text-sm font-semibold">Zaznaczone dni: {picked.length}</p>
            <Button size="sm" variant="ghost" onClick={() => setSelected([])}>
              Wyczyść
            </Button>
          </div>
          <BulkAnswer onAnswer={answerPicked} />
        </section>
      )}
    </>
  )
}
