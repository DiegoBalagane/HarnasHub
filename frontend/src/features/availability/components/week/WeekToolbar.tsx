import { dayStatusLabels } from '../../labels'
import { Icon } from '../../../../components/ui/Icon'

export type AvailabilityTab = 'upcoming' | 'history'

const legendDots = [
  { label: dayStatusLabels.Available, className: 'bg-success-500' },
  { label: dayStatusLabels.PartiallyAvailable, className: 'bg-warning-500' },
  { label: 'Urlop', className: 'bg-status-vacation' },
  { label: dayStatusLabels.Off, className: 'bg-control-border' },
  { label: dayStatusLabels.NotSet, className: 'border border-dashed border-control-border' },
]
const navClass =
  'max-lg:min-w-11 rounded-md border border-surface-border px-2 py-1 text-xs text-text-muted transition hover:border-control-border disabled:cursor-not-allowed disabled:opacity-30'

interface WeekToolbarProps {
  tab: AvailabilityTab
  onTabChange: (tab: AvailabilityTab) => void
  rangeLabel: string
  canGoBack: boolean
  canGoForward: boolean
  onPrev: () => void
  onNext: () => void
  onToday: () => void
}

/** Single compact line: Nadchodzące/Historia toggle, week navigation and a dot legend. */
export function WeekToolbar({
  tab,
  onTabChange,
  rangeLabel,
  canGoBack,
  canGoForward,
  onPrev,
  onNext,
  onToday,
}: WeekToolbarProps) {
  const tabClass = (active: boolean) =>
    `rounded px-2 py-0.5 transition ${active ? 'bg-surface-raised text-text' : 'text-text-subtle hover:text-text-muted'}`

  return (
    <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
      <div className="flex gap-1 rounded-md border border-surface-border p-0.5 text-xs">
        <button
          type="button"
          className={tabClass(tab === 'upcoming')}
          onClick={() => onTabChange('upcoming')}
        >
          Nadchodzące
        </button>
        <button type="button" className={tabClass(tab === 'history')} onClick={() => onTabChange('history')}>
          Historia
        </button>
      </div>

      <div className="flex items-center gap-1">
        <button
          type="button"
          aria-label="Poprzedni tydzień"
          disabled={!canGoBack}
          className={navClass}
          onClick={onPrev}
        >
          <Icon name="chevronLeft" className="h-4 w-4" />
        </button>
        <span className="min-w-24 text-center text-xs font-medium text-text">{rangeLabel}</span>
        <button
          type="button"
          aria-label="Następny tydzień"
          disabled={!canGoForward}
          className={navClass}
          onClick={onNext}
        >
          <Icon name="chevronRight" className="h-4 w-4" />
        </button>
        {tab === 'upcoming' && (
          <button type="button" className={navClass} onClick={onToday}>
            Dziś
          </button>
        )}
      </div>

      <ul
        aria-label="Legenda"
        className="ml-auto flex flex-wrap items-center gap-x-3 gap-y-1 text-[11px] text-text-muted"
      >
        {legendDots.map((item) => (
          <li key={item.label} className="flex items-center gap-1">
            <span className={`inline-block h-2.5 w-2.5 rounded-full ${item.className}`} />
            {item.label}
          </li>
        ))}
      </ul>
    </div>
  )
}
