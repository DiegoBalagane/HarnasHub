import { useState } from 'react'
import { Button } from '../../../../components/ui/Button'
import { IconButton } from '../../../../components/ui/IconButton'
import { SegmentedControl } from '../../../../components/ui/SegmentedControl'
import { dayStatusLabels } from '../../labels'

export type AvailabilityTab = 'upcoming' | 'history'

const tabs = [
  { id: 'upcoming', label: 'Nadchodzące' },
  { id: 'history', label: 'Historia' },
] as const

const legendDots = [
  { label: `${dayStatusLabels.Available}, cały dzień`, className: 'bg-success-500' },
  { label: `${dayStatusLabels.PartiallyAvailable} w godzinach`, className: 'bg-warning-500' },
  { label: 'Urlop', className: 'bg-status-vacation' },
  { label: dayStatusLabels.Off, className: 'bg-control-border' },
  { label: dayStatusLabels.NotSet, className: 'border border-dashed border-control-border' },
]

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

/** Upcoming/history switch, week navigation and the colour legend behind "?". */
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
  const [showLegend, setShowLegend] = useState(false)

  return (
    <div className="flex flex-wrap items-center gap-2">
      <SegmentedControl label="Zakres" options={tabs} value={tab} onChange={onTabChange} />

      <div className="flex items-center">
        <IconButton icon="chevronLeft" label="Poprzedni tydzień" disabled={!canGoBack} onClick={onPrev} />
        <span className="min-w-24 text-center text-sm font-medium">{rangeLabel}</span>
        <IconButton icon="chevronRight" label="Następny tydzień" disabled={!canGoForward} onClick={onNext} />
        {tab === 'upcoming' && (
          <Button size="sm" variant="secondary" onClick={onToday}>
            Dziś
          </Button>
        )}
      </div>

      <Button
        size="sm"
        variant="ghost"
        className="ml-auto"
        aria-label="Legenda kolorów"
        aria-expanded={showLegend}
        onClick={() => setShowLegend((value) => !value)}
      >
        ?
      </Button>
      {showLegend && (
        <ul aria-label="Legenda" className="flex w-full flex-wrap gap-x-3 gap-y-1 text-xs text-text-muted">
          {legendDots.map((item) => (
            <li key={item.label} className="flex items-center gap-1">
              <span className={`inline-block h-2.5 w-2.5 rounded-full ${item.className}`} />
              {item.label}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
