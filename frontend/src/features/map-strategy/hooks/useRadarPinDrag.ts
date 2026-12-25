import { useState, type PointerEvent, type RefObject } from 'react'

/** A pin being dragged: where it is now, as fractions of the radar. */
export interface PinDraft {
  id: string
  x: number
  y: number
  /** Distinguishes a real drag from a plain click. */
  moved: boolean
}

interface PinDragHandlers {
  /** The pointer was released without moving. */
  onTap: (id: string) => void
  /** The pin was dragged; call `done` once the new position is stored, until then the pin stays where dropped. */
  onDrop: (id: string, x: number, y: number, done: () => void) => void
}

/** Converts a pointer position into 0–1 coordinates of the given box. */
export function toFraction(rect: DOMRect, clientX: number, clientY: number) {
  const clamp = (value: number) => Math.min(1, Math.max(0, value))
  return { x: clamp((clientX - rect.left) / rect.width), y: clamp((clientY - rect.top) / rect.height) }
}

/** Pointer handling for pins that can be dragged around a radar image. */
export function useRadarPinDrag(
  containerRef: RefObject<HTMLElement | null>,
  { onTap, onDrop }: PinDragHandlers,
) {
  const [draft, setDraft] = useState<PinDraft | null>(null)

  function start(event: PointerEvent<HTMLElement>, pin: { id: string; x: number; y: number }) {
    event.preventDefault()
    event.stopPropagation()
    event.currentTarget.setPointerCapture(event.pointerId)
    setDraft({ id: pin.id, x: pin.x, y: pin.y, moved: false })
  }

  function move(event: PointerEvent<HTMLElement>) {
    const rect = containerRef.current?.getBoundingClientRect()
    if (!draft || !rect || rect.width === 0 || rect.height === 0) return
    setDraft({ id: draft.id, ...toFraction(rect, event.clientX, event.clientY), moved: true })
  }

  const cancel = () => setDraft(null)

  function end() {
    if (!draft) return
    if (draft.moved) {
      onDrop(draft.id, draft.x, draft.y, cancel)
    } else {
      onTap(draft.id)
      cancel()
    }
  }

  return { draft, start, move, end, cancel }
}
