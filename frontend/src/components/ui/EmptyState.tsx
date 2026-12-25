import type { ReactNode } from 'react'
import { Icon } from './Icon'
import type { IconName } from './iconPaths'

interface EmptyStateProps {
  /** What will be here, e.g. "Nie masz zadań." */
  title: string
  /** Who adds it or what to do next. */
  description?: ReactNode
  icon?: IconName
  /** One button. */
  action?: ReactNode
}

/** Friendly replacement for an empty list: what goes here and the one next step. */
export function EmptyState({ title, description, icon = 'inbox', action }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-center gap-2 rounded-xl bg-surface-card px-4 py-8 text-center">
      <Icon name={icon} className="h-8 w-8 text-text-subtle" />
      <p className="text-base font-medium text-text">{title}</p>
      {description && <p className="max-w-sm text-sm text-text-muted">{description}</p>}
      {action && <div className="mt-2">{action}</div>}
    </div>
  )
}
