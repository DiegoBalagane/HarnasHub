import React from 'react'
import type { DayStatusView } from '../../../services/availabilityApi'
import { dayStatusColors, vacationColor } from '../labels'
import { pillView } from '../weekModel'
import { NoteHint } from './NoteHint'

/** Renders one member's effective status for one day as a compact colored badge; a note (if any) also gets a visible dot with a tap-to-reveal popover, not just a hover title. */
export const DayStatusBadge = React.memo(function DayStatusBadge({ entry }: { entry: DayStatusView }) {
  const view = pillView(entry)
  const color = entry.isVacation ? vacationColor : dayStatusColors[entry.status]

  return (
    <span className="relative block">
      <span
        title={entry.note ?? view.label}
        className={`block truncate rounded-md border px-2 py-1 text-center text-xs ${color}`}
      >
        {view.text}
      </span>
      <NoteHint note={entry.note ?? null} />
    </span>
  )
})
