import { memo, type PointerEvent } from 'react'
import type { NadeEntry } from '../../../services/nadesApi'
import { grenadeTypeColors, grenadeTypeMarks } from '../labels'

interface NadePinProps {
  nade: NadeEntry
  /** Radar-relative coordinates to render at — the live drag position, which may differ from the saved one. */
  x: number
  y: number
  canEdit: boolean
  isSelected: boolean
  isDragging: boolean
  onDragStart: (event: PointerEvent<HTMLButtonElement>, nadeId: string) => void
  /** Opens or closes the details. */
  onOpen: (nadeId: string) => void
  /** The pointer or keyboard focus entered the pin (null: left it). */
  onHover: (nadeId: string | null) => void
}

/** A single grenade's landing spot on the radar; draggable by its author or Coach/Manager, always clickable to open its details. */
export const NadePin = memo(function NadePin({
  nade,
  x,
  y,
  canEdit,
  isSelected,
  isDragging,
  onDragStart,
  onOpen,
  onHover,
}: NadePinProps) {
  return (
    <div
      className="absolute -translate-x-1/2 -translate-y-1/2"
      style={{ left: `${x * 100}%`, top: `${y * 100}%` }}
      onPointerEnter={() => onHover(nade.id)}
      onPointerLeave={() => onHover(null)}
      onFocus={() => onHover(nade.id)}
      onBlur={() => onHover(null)}
    >
      <button
        type="button"
        // Stays round on the radar; the pseudo-element keeps the touch target large.
        data-compact
        title={nade.title}
        aria-label={nade.title}
        aria-pressed={isSelected}
        onPointerDown={canEdit ? (event) => onDragStart(event, nade.id) : undefined}
        // For editors the pointer is handled by the drag code; only keyboard clicks come through here.
        onClick={(event) => {
          if (!canEdit || event.detail === 0) onOpen(nade.id)
        }}
        className={`relative flex h-7 w-7 items-center justify-center rounded-full border border-black/40 text-xs font-bold text-surface-page shadow-md after:absolute after:-inset-2 ${grenadeTypeColors[nade.type]} ${
          canEdit ? 'cursor-grab touch-none active:cursor-grabbing' : 'cursor-pointer'
        } ${isDragging ? 'ring-2 ring-white' : ''} ${isSelected ? 'ring-2 ring-primary-300' : ''}`}
      >
        {grenadeTypeMarks[nade.type]}
      </button>
    </div>
  )
})
