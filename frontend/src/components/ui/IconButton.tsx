import type { ButtonHTMLAttributes, Ref } from 'react'
import { buttonBase, variantClasses, type ButtonVariant } from './buttonStyles'
import { Icon } from './Icon'
import type { IconName } from './iconPaths'

interface IconButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'aria-label'> {
  icon: IconName
  /** Accessible name, also shown as a tooltip. */
  label: string
  variant?: ButtonVariant
  ref?: Ref<HTMLButtonElement>
}

/** Square 44px button showing only an icon; `label` is mandatory. */
export function IconButton({
  icon,
  label,
  variant = 'ghost',
  type = 'button',
  className = '',
  ...rest
}: IconButtonProps) {
  return (
    <button
      type={type}
      aria-label={label}
      title={label}
      className={`${buttonBase} h-11 w-11 shrink-0 ${variantClasses[variant]} ${className}`}
      {...rest}
    >
      <Icon name={icon} />
    </button>
  )
}
