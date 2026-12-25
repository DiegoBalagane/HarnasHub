import type { ReactNode } from 'react'
import { Menu, type MenuItem } from './Menu'

interface PageHeaderProps {
  title: string
  description?: ReactNode
  /** Optional controls rendered on the right (ideally one main action). */
  actions?: ReactNode
  /** Secondary actions collected under "…". */
  menuItems?: MenuItem[]
}

/** Consistent page header: h1 and description on the left, actions on the right. */
export function PageHeader({ title, description, actions, menuItems }: PageHeaderProps) {
  const hasMenu = !!menuItems?.length

  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div className="min-w-0">
        <h1 className="text-2xl font-bold break-words lg:text-3xl">{title}</h1>
        {description && <p className="mt-1 text-sm text-text-muted">{description}</p>}
      </div>
      {(actions || hasMenu) && (
        <div className="flex max-w-full flex-wrap items-center gap-2">
          {actions}
          {hasMenu && <Menu label="Więcej akcji" items={menuItems} />}
        </div>
      )}
    </div>
  )
}
