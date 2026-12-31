import type { HTMLAttributes, ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { Icon } from './Icon'

/** Borderless surface that groups related content. */
export function Card({ className = '', ...rest }: HTMLAttributes<HTMLElement>) {
  return <section className={`min-w-0 rounded-xl bg-surface-card p-4 lg:p-5 ${className}`} {...rest} />
}

interface ListRowProps {
  title: ReactNode
  description?: ReactNode
  /** Avatar, icon or checkbox before the text. */
  leading?: ReactNode
  /** Badge or value after the text. */
  trailing?: ReactNode
  /** Makes the whole row a link. */
  to?: string
  /** Makes the whole row a button. */
  onClick?: () => void
  /** Separate controls (e.g. a menu) kept outside the clickable area. */
  actions?: ReactNode
}

/** List row at least 56px tall; with `to` or `onClick` the whole row is clickable. */
export function ListRow({ title, description, leading, trailing, to, onClick, actions }: ListRowProps) {
  const content = (
    <>
      {leading}
      <span className="flex min-w-0 flex-1 flex-col text-left">
        <span className="line-clamp-2 text-base break-words text-text lg:text-[0.9375rem]">{title}</span>
        {description && <span className="truncate text-sm text-text-muted">{description}</span>}
      </span>
      {trailing}
      {to && <Icon name="chevronRight" className="h-5 w-5 text-text-subtle" />}
    </>
  )
  const inner = 'flex min-h-14 min-w-0 flex-1 items-center gap-3 rounded-lg px-2 py-1'
  const interactive = `${inner} transition-colors hover:bg-surface-raised`

  return (
    <div className="flex items-center gap-1">
      {to ? (
        <Link to={to} className={interactive}>
          {content}
        </Link>
      ) : onClick ? (
        <button type="button" onClick={onClick} className={interactive}>
          {content}
        </button>
      ) : (
        <div className={inner}>{content}</div>
      )}
      {actions}
    </div>
  )
}
