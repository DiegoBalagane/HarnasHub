import type { KeyboardEvent } from 'react'

/** Arrow/Home/End navigation inside a group of items: focuses the target and returns its index (or null). */
export function moveFocusByKey(event: KeyboardEvent<HTMLElement>, selector: string): number | null {
  const items = Array.from(event.currentTarget.querySelectorAll<HTMLElement>(selector))
  const current = items.indexOf(document.activeElement as HTMLElement)
  if (current === -1) return null

  const steps: Record<string, number> = {
    ArrowRight: current + 1,
    ArrowDown: current + 1,
    ArrowLeft: current - 1,
    ArrowUp: current - 1,
    Home: 0,
    End: items.length - 1,
  }
  if (!(event.key in steps)) return null

  event.preventDefault()
  const next = (steps[event.key] + items.length) % items.length
  items[next].focus()
  return next
}
