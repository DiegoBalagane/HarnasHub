import { useRef, type RefObject } from 'react'
import { animateOut } from './animateOut'

const exitMs = 180

/** Wraps a dialog's close so that its panel leaves with an animation first; repeated calls are ignored meanwhile. */
export function useExitClose(
  panelRef: RefObject<HTMLElement | null>,
  onClose: () => void,
  to: () => Keyframe,
) {
  const leaving = useRef(false)

  return () => {
    if (leaving.current) return
    leaving.current = true
    animateOut(panelRef.current, to(), exitMs, () => {
      leaving.current = false
      onClose()
    })
  }
}

/** Matches `(min-width: …px)`; false where media queries are unavailable. */
export function isAtLeast(width: number): boolean {
  return window.matchMedia?.(`(min-width: ${width}px)`).matches ?? false
}
