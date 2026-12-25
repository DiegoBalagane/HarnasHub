import { useRef, type PointerEvent, type RefObject } from 'react'

/** Drag distance (share of the panel height) or speed (px/ms) that closes a bottom sheet. */
const closeDistance = 0.25
const closeVelocity = 0.11
const sideLayoutQuery = '(min-width: 1024px)'

/** Drag-down-to-close for a bottom sheet's handle; inactive when the sheet is a side panel. */
export function useSheetDrag(panelRef: RefObject<HTMLElement | null>, onClose: () => void) {
  const start = useRef<{ y: number; time: number } | null>(null)

  function reset() {
    start.current = null
    if (panelRef.current) panelRef.current.style.transform = ''
  }

  return {
    onPointerDown(event: PointerEvent<HTMLElement>) {
      if (window.matchMedia?.(sideLayoutQuery).matches) return
      if ((event.target as HTMLElement).closest('button, a')) return
      start.current = { y: event.clientY, time: event.timeStamp }
      event.currentTarget.setPointerCapture(event.pointerId)
    },
    onPointerMove(event: PointerEvent<HTMLElement>) {
      if (!start.current || !panelRef.current) return
      panelRef.current.style.transform = `translateY(${Math.max(0, event.clientY - start.current.y)}px)`
    },
    onPointerUp(event: PointerEvent<HTMLElement>) {
      if (!start.current || !panelRef.current) return
      const distance = event.clientY - start.current.y
      const velocity = distance / Math.max(1, event.timeStamp - start.current.time)
      const shouldClose =
        distance > panelRef.current.offsetHeight * closeDistance || (distance > 8 && velocity > closeVelocity)
      reset()
      if (shouldClose) onClose()
    },
    onPointerCancel: reset,
  }
}
