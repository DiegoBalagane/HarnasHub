import type { ReactNode } from 'react'
import { Icon } from './Icon'
import type { IconName } from './iconPaths'

/** Meaning of a badge colour. */
export type BadgeTone = 'neutral' | 'success' | 'warning' | 'danger' | 'info' | 'vacation'

const toneClasses: Record<BadgeTone, string> = {
  neutral: 'bg-surface-raised text-text-muted',
  success: 'bg-success-500/15 text-success-400',
  warning: 'bg-warning-500/15 text-warning-400',
  danger: 'bg-danger-500/15 text-danger-400',
  info: 'bg-info-500/15 text-info-300',
  vacation: 'bg-status-vacation/15 text-status-vacation',
}

/** Status pill; give a status both an icon and a word so colour is never the only signal. */
export function Badge({
  tone = 'neutral',
  icon,
  children,
}: {
  tone?: BadgeTone
  icon?: IconName
  children: ReactNode
}) {
  return (
    <span
      className={`inline-flex max-w-full items-center gap-1 rounded-full px-2 py-0.5 text-xs font-medium ${toneClasses[tone]}`}
    >
      {icon && <Icon name={icon} className="h-3.5 w-3.5" />}
      <span className="truncate">{children}</span>
    </span>
  )
}
