import React from 'react'
import type { DayEntry } from '../../../../services/availabilityApi'
import { pillView, type PillKind } from '../../weekModel'
import { Icon } from '../../../../components/ui/Icon'

const kindClass: Record<PillKind, string> = {
  available: 'border-success-700 bg-success-950 text-success-300',
  partial: 'border-warning-700 bg-warning-950 text-warning-300',
  vacation: 'border-status-vacation bg-status-vacation/15 text-status-vacation',
  off: 'border-surface-border bg-surface-card text-text-subtle',
  none: 'border-dashed border-surface-border text-text-subtle',
}

interface AvailabilityPillProps {
  entry: DayEntry | undefined
  /** Accessible prefix, usually "<player> <date>". */
  name: string
  /** Own row: slightly stronger look. */
  mine: boolean
  /** Editable cells open the editor. */
  editable: boolean
  active: boolean
  /** Called with the screen rect on click; used by editable cells and by cells that carry a note. */
  onOpen: (rect: DOMRect) => void
}

/** Slim status pill for one player on one day: colour by status, hours or "Cały dzień" when available, dashed outline for no answer, note icon when there is a note to open. */
export const AvailabilityPill = React.memo(function AvailabilityPill({
  entry,
  name,
  mine,
  editable,
  active,
  onOpen,
}: AvailabilityPillProps) {
  const view = pillView(entry)
  const className = `relative flex h-full max-h-11 min-h-11 w-full items-center justify-center truncate rounded-full border px-1 text-xs leading-none ${
    kindClass[view.kind]
  } ${mine ? 'font-semibold' : ''} ${active ? 'ring-2 ring-text' : ''}`
  const hasNote = Boolean(entry?.note)
  const accessibleName = `${name}: ${view.label}${hasNote ? ', jest notatka' : ''}`
  const content = (
    <span className="flex min-w-0 items-center gap-1">
      {/* "Cały dzień" goes onto two lines in a narrow column instead of being cut off. */}
      <span
        className={`min-w-0 ${view.text.includes(' ') ? 'text-center leading-tight whitespace-normal' : 'truncate'}`}
      >
        {view.text}
      </span>
      {hasNote && (
        <span className="flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-primary-500 text-primary-950">
          <Icon name="note" className="h-3.5 w-3.5" />
        </span>
      )}
    </span>
  )

  if (!editable && !hasNote) {
    return (
      <div role="img" aria-label={accessibleName} title={view.label} className={className}>
        {content}
      </div>
    )
  }

  return (
    <button
      type="button"
      aria-label={accessibleName}
      title={`${view.label} — kliknij, aby ${editable ? 'zmienić' : 'przeczytać notatkę'}`}
      onClick={(event) => onOpen(event.currentTarget.getBoundingClientRect())}
      className={`${className} cursor-pointer transition hover:brightness-125`}
    >
      {content}
    </button>
  )
})
