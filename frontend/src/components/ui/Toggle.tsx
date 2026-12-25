import type { InputHTMLAttributes, ReactNode } from 'react'

type ToggleProps = Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> & { label: ReactNode }

const rowClass = 'flex min-h-11 cursor-pointer items-center gap-3 text-sm text-text has-disabled:opacity-50'

/** Checkbox with its label; the whole 44px row is clickable. */
export function Checkbox({ label, className = '', ...rest }: ToggleProps) {
  return (
    <label className={`${rowClass} ${className}`}>
      <input type="checkbox" className="h-5 w-5 shrink-0 accent-primary-500" {...rest} />
      <span className="min-w-0">{label}</span>
    </label>
  )
}

/** On/off switch with its label (a checkbox exposed as `role="switch"`). */
export function Switch({ label, className = '', ...rest }: ToggleProps) {
  return (
    <label className={`${rowClass} justify-between ${className}`}>
      <span className="min-w-0">{label}</span>
      <span className="relative inline-flex h-6 w-11 shrink-0">
        <input
          type="checkbox"
          role="switch"
          className="peer absolute inset-0 z-10 cursor-pointer opacity-0"
          {...rest}
        />
        <span className="h-full w-full rounded-full bg-control-border transition-colors peer-checked:bg-primary-500 peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-primary-500" />
        <span className="absolute top-0.5 left-0.5 h-5 w-5 rounded-full bg-white transition-transform duration-[160ms] peer-checked:translate-x-5" />
      </span>
    </label>
  )
}
