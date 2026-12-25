import { Button } from '../../../../components/ui/Button'
import { SegmentedControl } from '../../../../components/ui/SegmentedControl'
import type { CalendarView } from '../../calendarGrid'
import { Icon } from '../../../../components/ui/Icon'

const viewOptions: readonly { id: CalendarView; label: string }[] = [
  { id: 'month', label: 'Miesiąc' },
  { id: 'week', label: 'Tydzień' },
  { id: 'agenda', label: 'Agenda' },
]

interface CalendarHeaderProps {
  label: string
  view: CalendarView
  onViewChange: (view: CalendarView) => void
  onPrev: () => void
  onNext: () => void
  onToday: () => void
}

/** Calendar toolbar: Today, prev/next, the current range label and the view switcher. */
export function CalendarHeader({ label, view, onViewChange, onPrev, onNext, onToday }: CalendarHeaderProps) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-2">
      <div className="flex items-center gap-2">
        <Button variant="secondary" size="sm" onClick={onToday}>
          Dziś
        </Button>
        <Button variant="ghost" size="sm" aria-label="Poprzedni" onClick={onPrev}>
          <Icon name="chevronLeft" className="h-4 w-4" />
        </Button>
        <Button variant="ghost" size="sm" aria-label="Następny" onClick={onNext}>
          <Icon name="chevronRight" className="h-4 w-4" />
        </Button>
        <h2 className="text-base font-semibold text-white first-letter:uppercase">{label}</h2>
      </div>
      <SegmentedControl label="Widok kalendarza" options={viewOptions} value={view} onChange={onViewChange} />
    </div>
  )
}
