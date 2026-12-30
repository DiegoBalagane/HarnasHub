import { useEffect, useRef } from 'react'
import { IconButton } from '../../../components/ui/IconButton'
import type { SwipeHandlers } from '../../../components/useSwipe'

/** Props of {@link ResultPager}. */
interface ResultPagerProps {
  /** What is being counted, e.g. "Granat". */
  label: string
  /** Position of the shown result, from 0. */
  index: number
  count: number
  onChange: (index: number) => void
  swipe: SwipeHandlers
}

/** Previous and next result with a "2 z 5" counter; Shift + ←/→ does the same (plain arrows move inside a tactic). */
export function ResultPager({ label, index, count, onChange, swipe }: ResultPagerProps) {
  const change = useRef(onChange)
  useEffect(() => {
    change.current = onChange
  })

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (!event.shiftKey || event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return
      if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return
      if (event.target instanceof HTMLElement && event.target.closest('input, select, textarea, dialog'))
        return
      event.preventDefault()
      change.current(index + (event.key === 'ArrowLeft' ? -1 : 1))
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [index])

  return (
    <div className="flex w-full items-center justify-center gap-3 sm:w-auto" {...swipe}>
      <IconButton
        icon="chevronLeft"
        label="Poprzedni wynik"
        variant="secondary"
        disabled={index === 0}
        onClick={() => onChange(index - 1)}
      />
      <p aria-live="polite" className="min-w-36 text-center font-medium tabular-nums">
        {label} {index + 1} z {count}
      </p>
      <IconButton
        icon="chevronRight"
        label="Następny wynik"
        variant="secondary"
        disabled={index === count - 1}
        onClick={() => onChange(index + 1)}
      />
    </div>
  )
}
