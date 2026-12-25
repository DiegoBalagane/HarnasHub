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
  /** Editable cells render as buttons that report their screen rect to the caller. */
  editable: boolean
  active: boolean
  onOpen?: (rect: DOMRect) => void
}

/** Slim status pill for one player on one day: colour by status, hours for partial, dashed outline for no answer. */
export const AvailabilityPill = React.memo(function AvailabilityPill({
  entry,
  name,
  mine,
  editable,
  active,
  onOpen,
}: AvailabilityPillProps) {
  const view = pillView(entry)
  const className = `relative flex h-full max-h-11 min-h-11 w-full items-center justify-center truncate rounded-full border px-2 text-xs leading-none ${
    kindClass[view.kind]
  } ${mine ? 'font-semibold' : ''} ${active ? 'ring-2 ring-text' : ''}`
  const title = entry?.note ? `${view.label} — ${entry.note}` : view.label
  // The note is shown on the pill itself (truncated), the full text in the tooltip — a lone dot was easy to miss.
  const content = (
    <span className="min-w-0 truncate">
      {view.text}
      {entry?.note && (
        <span className="opacity-80">
          {' '}
          · <Icon name="note" className="inline h-3 w-3" /> {entry.note}
        </span>
      )}
    </span>
  )

  if (!editable) {
    return (
      <div role="img" aria-label={`${name}: ${view.label}`} title={title} className={className}>
        {content}
      </div>
    )
  }

  return (
    <button
      type="button"
      aria-label={`${name}: ${view.label}`}
      title={`${title} — kliknij, aby zmienić`}
      onClick={(event) => onOpen?.(event.currentTarget.getBoundingClientRect())}
      className={`${className} cursor-pointer transition hover:brightness-125`}
    >
      {content}
    </button>
  )
})
