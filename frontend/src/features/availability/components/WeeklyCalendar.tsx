import { useCallback, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { IconButton } from '../../../components/ui/IconButton'
import type { CalendarEvent } from '../../../services/calendarApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useUpcomingEvents } from '../../calendar/hooks/useCalendar'
import { useIsDesktop } from '../../calendar/hooks/useIsDesktop'
import { eligibleBulkDays } from '../bulkDays'
import { useWeekAvailability } from '../hooks/useAvailability'
import { compareSections } from '../rosterSections'
import { addDaysIso, buildWeekDates, entryFor, toIsoDate } from '../weekDates'
import { DayAvailabilityEditor } from './DayAvailabilityEditor'
import { BulkAvailabilityDialog } from './week/BulkAvailabilityDialog'
import { CellPopover } from './week/CellPopover'
import { NoteView, WeekNotes } from './week/WeekNotes'
import { WeekGrid } from './week/WeekGrid'
import { WeekToolbar, type AvailabilityTab } from './week/WeekToolbar'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

const rangeFormatter = new Intl.DateTimeFormat('pl-PL', { day: '2-digit', month: '2-digit' })

/** Weekly availability: compact day headers with fill bars, slim status pills and a cell popover editor. On phones it shows a single day with prev/next arrows. */
export function WeeklyCalendar() {
  const currentUserId = useAuthStore((state) => state.userId)
  const isDesktop = useIsDesktop()
  // A rolling window starting today, not the Monday of the calendar week — otherwise "Upcoming" on a
  // Sunday would show mostly days that already passed instead of what's actually coming up.
  const currentWeekStart = useMemo(() => toIsoDate(new Date()), [])
  const [searchParams, setSearchParams] = useSearchParams()
  const tab: AvailabilityTab = searchParams.get('range') === 'history' ? 'history' : 'upcoming'
  const [weekStart, setWeekStart] = useState(() =>
    tab === 'history' ? addDaysIso(currentWeekStart, -7) : currentWeekStart,
  )
  const [dayIndex, setDayIndex] = useState(0)
  const [cell, setCell] = useState<{ userId: string; date: string; rect: DOMRect } | null>(null)
  const [isBulkOpen, setIsBulkOpen] = useState(false)
  const { data, isLoading, isError } = useWeekAvailability(weekStart)
  const { data: events } = useUpcomingEvents()

  const weekDates = useMemo(() => buildWeekDates(weekStart), [weekStart])
  const todayIso = toIsoDate(new Date())
  const isHistory = tab === 'history'
  const visibleDates = useMemo(
    () => (isDesktop ? weekDates : [weekDates[dayIndex]]),
    [isDesktop, weekDates, dayIndex],
  )

  const eventsByDate = useMemo(() => {
    const grouped = new Map<string, CalendarEvent[]>()
    for (const event of events ?? []) {
      const key = toIsoDate(new Date(event.startsAtUtc))
      grouped.set(key, [...(grouped.get(key) ?? []), event])
    }
    return grouped
  }, [events])

  const members = useMemo(
    () =>
      [...(data?.members ?? [])].sort((left, right) => {
        // Main squad above the bench, matching the backend's own ordering.
        const sectionDiff = compareSections(left, right)
        if (sectionDiff !== 0) return sectionDiff
        return (left.inGameNickname ?? left.displayName).localeCompare(
          right.inGameNickname ?? right.displayName,
          'pl',
        )
      }),
    [data],
  )
  const myRow = members.find((member) => member.userId === currentUserId)

  const cellMember = cell ? members.find((member) => member.userId === cell.userId) : undefined

  const closeCell = useCallback(() => setCell(null), [])
  // Past days live exclusively in the History tab (read-only), matching the backend's not-in-the-past edit rule.
  const canEditDate = useCallback((date: string) => !isHistory && date >= todayIso, [isHistory, todayIso])
  const openCell = useCallback(
    (userId: string, date: string, rect: DOMRect) => setCell({ userId, date, rect }),
    [],
  )

  const canEditCell = cell !== null && cell.userId === currentUserId && canEditDate(cell.date)

  function goToWeek(next: string, nextDayIndex = 0) {
    setWeekStart(next)
    setDayIndex(nextDayIndex)
    setCell(null)
  }

  function switchTab(next: AvailabilityTab) {
    setSearchParams(
      (current) => {
        const params = new URLSearchParams(current)
        params.set('range', next)
        return params
      },
      { replace: true },
    )
    goToWeek(next === 'history' ? addDaysIso(currentWeekStart, -7) : currentWeekStart)
  }

  const canGoBack = isHistory || weekStart > currentWeekStart
  const canGoForward = !isHistory || addDaysIso(weekStart, 7) < currentWeekStart

  function stepDay(delta: number) {
    const next = dayIndex + delta
    if (next < 0) {
      if (canGoBack) goToWeek(addDaysIso(weekStart, -7), 6)
    } else if (next > 6) {
      if (canGoForward) goToWeek(addDaysIso(weekStart, 7), 0)
    } else {
      setDayIndex(next)
      setCell(null)
    }
  }

  const rangeLabel = `${rangeFormatter.format(new Date(`${weekDates[0]}T00:00`))} – ${rangeFormatter.format(new Date(`${weekDates[6]}T00:00`))}`
  const hasData = !isLoading && !isError && members.length > 0
  const rowProps = {
    dates: visibleDates,
    currentUserId,
    canEditDate,
    activeCell: cell,
    onCellOpen: openCell,
    onBulk: myRow && !isHistory ? () => setIsBulkOpen(true) : undefined,
  }

  return (
    <section
      aria-labelledby="team-week-title"
      className="flex w-full min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-3"
    >
      <h2 id="team-week-title" className="text-lg font-semibold">
        Drużyna
      </h2>
      <WeekToolbar
        tab={tab}
        onTabChange={switchTab}
        rangeLabel={rangeLabel}
        canGoBack={canGoBack}
        canGoForward={canGoForward}
        onPrev={() => goToWeek(addDaysIso(weekStart, -7))}
        onNext={() => goToWeek(addDaysIso(weekStart, 7))}
        onToday={() => goToWeek(currentWeekStart)}
      />

      {isHistory && (
        <p className="text-xs text-text-subtle">
          Historia jest tylko do odczytu — edycja dotyczy dzisiaj i kolejnych dni.
        </p>
      )}
      {isLoading && <SectionLoading label="Ładowanie dostępności…" />}
      {isError && <SectionError message="Nie udało się pobrać dostępności." />}
      {!isLoading && !isError && members.length === 0 && (
        <p className="text-text-muted">Brak członków drużyny do wyświetlenia.</p>
      )}

      {hasData && !isDesktop && (
        <div className="flex items-center justify-between gap-2">
          <IconButton icon="chevronLeft" label="Poprzedni dzień" onClick={() => stepDay(-1)} />
          <span className="text-xs text-text-muted">Dzień {dayIndex + 1} z 7</span>
          <IconButton icon="chevronRight" label="Następny dzień" onClick={() => stepDay(1)} />
        </div>
      )}

      {hasData && (
        <>
          <WeekGrid members={members} todayIso={todayIso} eventsByDate={eventsByDate} {...rowProps} />
          <WeekNotes members={members} dates={weekDates} />
        </>
      )}

      {cell && cellMember && (
        <CellPopover
          anchor={cell.rect}
          onClose={closeCell}
          title={canEditCell ? 'Edycja dostępności' : 'Notatka'}
        >
          {canEditCell ? (
            <DayAvailabilityEditor
              key={cell.date}
              date={cell.date}
              entry={entryFor(cellMember, cell.date)}
              onClose={closeCell}
            />
          ) : (
            <NoteView member={cellMember} date={cell.date} onClose={closeCell} />
          )}
        </CellPopover>
      )}

      {isBulkOpen && myRow && (
        <BulkAvailabilityDialog
          member={myRow}
          dates={weekDates}
          eligible={eligibleBulkDays(myRow, weekDates, todayIso)}
          onClose={() => setIsBulkOpen(false)}
        />
      )}
    </section>
  )
}
