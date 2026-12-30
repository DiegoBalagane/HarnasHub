import { useEffect, useRef } from 'react'
import type { TacticStep } from '../../../../services/tacticsApi'
import { formatRoundTime } from '../import/demoImport'

interface StepStripProps {
  steps: readonly TacticStep[]
  stepIndex: number
  onSelect: (index: number) => void
  className?: string
}

/** The steps of a tactic as numbered chips; scrolls sideways when they do not fit. */
export function StepStrip({ steps, stepIndex, onSelect, className = '' }: StepStripProps) {
  const listRef = useRef<HTMLOListElement>(null)

  // Scrolls the strip itself: scrollIntoView would move the whole page as well.
  useEffect(() => {
    const list = listRef.current
    const chip = list?.children[stepIndex] as HTMLElement | undefined
    if (!list || !chip) return
    const offset = chip.offsetLeft - list.offsetLeft
    if (offset < list.scrollLeft || offset + chip.offsetWidth > list.scrollLeft + list.clientWidth) {
      list.scrollLeft = offset
    }
  }, [stepIndex])

  return (
    <ol ref={listRef} aria-label="Momenty" className={`flex min-w-0 gap-1 overflow-x-auto ${className}`}>
      {steps.map((step, index) => (
        <li key={index} className="shrink-0">
          <button
            type="button"
            aria-current={index === stepIndex ? 'step' : undefined}
            title={step.second === null ? undefined : formatRoundTime(step.second)}
            onClick={() => onSelect(index)}
            className={`min-h-11 rounded-lg px-3 text-sm whitespace-nowrap lg:min-h-9 ${
              index === stepIndex
                ? 'bg-primary-500 font-medium text-primary-950'
                : 'bg-surface-raised text-text-muted hover:text-text'
            }`}
          >
            {index + 1}. {step.title || 'Bez tytułu'}
          </button>
        </li>
      ))}
    </ol>
  )
}
