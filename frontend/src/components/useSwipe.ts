import { useRef, type TouchEvent } from 'react'

const SWIPE_PIXELS = 50

/** Touch handlers calling `onPrevious` or `onNext` on a sideways swipe; vertical scrolling is left alone. */
export function useSwipe(onPrevious: () => void, onNext: () => void) {
  const start = useRef<{ x: number; y: number } | null>(null)

  return {
    onTouchStart(event: TouchEvent) {
      start.current = { x: event.touches[0].clientX, y: event.touches[0].clientY }
    },
    onTouchEnd(event: TouchEvent) {
      const from = start.current
      start.current = null
      if (!from) return
      const dx = event.changedTouches[0].clientX - from.x
      const dy = event.changedTouches[0].clientY - from.y
      if (Math.abs(dx) < SWIPE_PIXELS || Math.abs(dx) < Math.abs(dy) * 2) return
      if (dx < 0) onNext()
      else onPrevious()
    },
  }
}

export type SwipeHandlers = ReturnType<typeof useSwipe>
