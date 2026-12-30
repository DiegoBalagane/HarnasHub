import { memo } from 'react'
import { Icon } from './Icon'
import type { IconName } from './iconPaths'
import { moveFocusByKey } from './rovingKeys'

/** The three availability answers; the same names the API uses. */
export type ChoiceValue = 'Available' | 'Maybe' | 'Unavailable'

const choices: { value: ChoiceValue; label: string; icon: IconName; checked: string }[] = [
  {
    value: 'Available',
    label: 'Dostępny',
    icon: 'check',
    checked: 'border-success-400 bg-success-500/20 text-success-300',
  },
  {
    value: 'Maybe',
    label: 'Częściowo',
    icon: 'minus',
    checked: 'border-warning-400 bg-warning-500/20 text-warning-300',
  },
  {
    value: 'Unavailable',
    label: 'Nie gram',
    icon: 'close',
    checked: 'border-danger-400 bg-danger-500/20 text-danger-300',
  },
]

interface StatusChoiceProps {
  /** Accessible name of the group, e.g. "Dostępność na dziś". */
  label: string
  value: ChoiceValue | null
  onChange: (value: ChoiceValue) => void
  disabled?: boolean
  /** `md` = 48px (main answer), `sm` = 44px. */
  size?: 'sm' | 'md'
}

/** Three equal one-tap buttons for availability, marked by colour, icon and word. */
export const StatusChoice = memo(function StatusChoice({
  label,
  value,
  onChange,
  disabled,
  size = 'md',
}: StatusChoiceProps) {
  return (
    <div
      role="radiogroup"
      aria-label={label}
      className="grid w-full grid-cols-3 gap-2"
      onKeyDown={(event) => {
        // Arrows only move focus: selecting saves, so it takes Space/Enter.
        moveFocusByKey(event, '[role="radio"]')
      }}
    >
      {choices.map((choice, index) => {
        const checked = choice.value === value
        return (
          <button
            key={choice.value}
            type="button"
            role="radio"
            aria-checked={checked}
            tabIndex={checked || (value === null && index === 0) ? 0 : -1}
            disabled={disabled}
            onClick={() => onChange(choice.value)}
            className={`flex min-w-0 touch-manipulation flex-wrap content-center items-center justify-center gap-x-1 rounded-lg border px-0.5 text-[0.8125rem] font-medium sm:text-sm transition-[color,background-color,border-color,scale] duration-[160ms] active:scale-[0.97] disabled:opacity-50 ${
              size === 'md' ? 'min-h-12' : 'min-h-11'
            } ${checked ? choice.checked : 'border-control-border text-text-muted hover:bg-surface-raised'}`}
          >
            <Icon name={choice.icon} className={`h-4 w-4 ${checked ? 'anim-check' : ''}`} />
            <span className="max-w-full truncate">{choice.label}</span>
          </button>
        )
      })}
    </div>
  )
})
