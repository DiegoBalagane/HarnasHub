/** Visual variants: primary = main action, secondary = neutral, danger = destructive, ghost = low-emphasis. */
export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost'
/** Button sizes: md is 44px tall; sm looks 36px tall but keeps a 44px touch target. */
export type ButtonSize = 'sm' | 'md'

/** Colour classes per button variant. */
export const variantClasses: Record<ButtonVariant, string> = {
  primary: 'bg-primary-500 text-primary-950 hover:bg-primary-400',
  secondary: 'border border-control-border text-text hover:bg-surface-raised',
  danger: 'bg-danger-600 text-white hover:bg-danger-700',
  ghost: 'text-text-muted hover:bg-surface-raised hover:text-text',
}

/** Behaviour shared by every button: press feedback, disabled state, no double-tap zoom. */
export const buttonBase =
  'relative inline-flex touch-manipulation items-center justify-center gap-2 rounded-lg font-medium transition-[color,background-color,border-color,opacity,scale] duration-[120ms] ease-out active:scale-[0.97] disabled:pointer-events-none disabled:opacity-50'

/** Invisible extension that grows a 36px control to a 44px touch target. */
export const touchExtension = "after:absolute after:inset-x-0 after:-inset-y-1 after:content-['']"
