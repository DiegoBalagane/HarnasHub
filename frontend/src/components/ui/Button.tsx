import type { ButtonHTMLAttributes, Ref } from 'react'
import {
  buttonBase,
  touchExtension,
  variantClasses,
  type ButtonSize,
  type ButtonVariant,
} from './buttonStyles'
import { Spinner } from './Spinner'

export type { ButtonSize, ButtonVariant } from './buttonStyles'

const sizeClasses: Record<ButtonSize, string> = {
  sm: `min-h-9 px-3 text-xs ${touchExtension}`,
  md: 'min-h-11 px-4 text-sm',
}

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant
  size?: ButtonSize
  /** Shows a spinner over the label (the width does not change) and blocks further clicks. */
  isLoading?: boolean
  ref?: Ref<HTMLButtonElement>
}

/** Shared button with consistent colours, touch-friendly sizes, loading and disabled states. */
export function Button({
  variant = 'primary',
  size = 'md',
  type = 'button',
  className = '',
  isLoading = false,
  disabled,
  children,
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled || isLoading}
      aria-busy={isLoading || undefined}
      className={`${buttonBase} ${variantClasses[variant]} ${sizeClasses[size]} ${className}`}
      {...rest}
    >
      {isLoading ? (
        <>
          <span className="opacity-0">{children}</span>
          <span className="absolute inset-0 flex items-center justify-center">
            <Spinner />
          </span>
        </>
      ) : (
        children
      )}
    </button>
  )
}
