import { memo } from 'react'
import { moveFocusByKey } from './rovingKeys'

interface SegmentedControlProps<T extends string> {
  /** Accessible name of the group. */
  label: string
  options: readonly { id: T; label: string }[]
  value: T
  onChange: (id: T) => void
  className?: string
}

/** Compact either/or switch (a radio group) for views and filters. */
function SegmentedControlInner<T extends string>({
  label,
  options,
  value,
  onChange,
  className = '',
}: SegmentedControlProps<T>) {
  return (
    <div
      role="radiogroup"
      aria-label={label}
      className={`inline-flex max-w-full gap-1 overflow-x-auto rounded-lg bg-surface-raised p-1 ${className}`}
      onKeyDown={(event) => {
        const next = moveFocusByKey(event, '[role="radio"]')
        if (next !== null) onChange(options[next].id)
      }}
    >
      {options.map((option, index) => {
        const checked = option.id === value
        return (
          <button
            key={option.id}
            type="button"
            role="radio"
            aria-checked={checked}
            tabIndex={checked || (index === 0 && !options.some((other) => other.id === value)) ? 0 : -1}
            onClick={() => onChange(option.id)}
            className={`min-h-11 flex-auto shrink-0 rounded-md px-2 text-sm whitespace-nowrap transition-colors sm:px-3 lg:min-h-9 ${
              checked ? 'bg-surface-card font-medium text-text' : 'text-text-muted hover:text-text'
            }`}
          >
            {option.label}
          </button>
        )
      })}
    </div>
  )
}

export const SegmentedControl = memo(SegmentedControlInner) as typeof SegmentedControlInner
