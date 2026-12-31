import { memo } from 'react'
import { Icon } from './Icon'
import type { IconName } from './iconPaths'
import { moveFocusByKey } from './rovingKeys'

/** The two availability answers; the same names the event API uses. */
export type ChoiceValue = 'Available' | 'Unavailable'

const choices: { value: ChoiceValue; label: string; icon: IconName; checked: string; pending: string }[] = [
  {
    value: 'Available',
    label: 'Dostępny',
    icon: 'check',
    checked: 'border-success-400 bg-success-500/20 text-success-300',
    pending: 'border-dashed border-success-400 text-success-300',
  },
  {
    value: 'Unavailable',
    label: 'Niedostępny',
    icon: 'close',
    checked: 'border-danger-400 bg-danger-500/20 text-danger-300',
    pending: 'border-dashed border-danger-400 text-danger-300',
  },
]

interface StatusChoiceProps {
  /** Accessible name of the group, e.g. "Dostępność na dziś". */
  label: string
  value: ChoiceValue | null
  onChange: (value: ChoiceValue) => void
  /** The selected answer is not saved yet: it gets a dashed outline instead of a fill. */
  pending?: boolean
  disabled?: boolean
  /** `md` = 48px (main answer), `sm` = 44px. */
  size?: 'sm' | 'md'
}

/** Two equal one-tap buttons for availability, marked by colour, icon and word. */
export const StatusChoice = memo(function StatusChoice({
  label,
  value,
  onChange,
  pending = false,
  disabled,
  size = 'md',
}: StatusChoiceProps) {
  return (
    <div
      role="radiogroup"
      aria-label={label}
      className="grid w-full min-w-0 grid-cols-2 gap-2"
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
            className={`flex min-w-0 touch-manipulation items-center justify-center gap-1 rounded-lg border px-1 text-[0.8125rem] font-medium whitespace-nowrap transition-[color,background-color,border-color,scale] duration-[160ms] active:scale-[0.97] disabled:opacity-50 sm:text-sm ${
              size === 'md' ? 'min-h-12' : 'min-h-11'
            } ${
              checked
                ? choice[pending ? 'pending' : 'checked']
                : 'border-control-border text-text-muted hover:bg-surface-raised'
            }`}
          >
            <Icon name={choice.icon} className={`h-4 w-4 shrink-0 ${checked ? 'anim-check' : ''}`} />
            <span className="min-w-0 truncate">{choice.label}</span>
          </button>
        )
      })}
    </div>
  )
})
