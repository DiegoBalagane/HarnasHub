import { memo } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { NavIcon } from './NavIcon'
import { bottomNavItems, isNavItemActive } from './navItems'
import { useKeyboardOpen } from './useKeyboardOpen'
import { useOpenTaskCount } from './useOpenTaskCount'

const slotClass =
  'relative flex min-h-14 min-w-0 flex-col items-center justify-center gap-0.5 text-xs font-medium focus-visible:-outline-offset-2'

function CountBadge({ count }: { count: number }) {
  return (
    <span className="absolute top-0.5 left-1/2 ml-2.5 min-w-5 rounded-full bg-primary-500 px-1 text-center text-xs leading-5 font-semibold text-primary-950 tabular-nums">
      {count > 99 ? '99+' : count}
      <span className="sr-only"> zadań do zrobienia</span>
    </span>
  )
}

/** Fixed five-slot navigation for phones and tablets; hidden while typing. */
export const BottomNav = memo(function BottomNav({
  onMore,
  moreOpen,
}: {
  onMore: () => void
  moreOpen: boolean
}) {
  const { pathname } = useLocation()
  const isCoach = useIsCoachOrManager()
  const taskCount = useOpenTaskCount()
  const keyboardOpen = useKeyboardOpen()
  const items = bottomNavItems(isCoach)
  const moreActive = !items.some((item) => isNavItemActive(item, pathname))
  const tasksInBar = items.some((item) => item.to === '/tasks')

  if (keyboardOpen) return null

  return (
    <nav
      aria-label="Menu dolne"
      className="fixed inset-x-0 bottom-0 z-30 grid grid-cols-5 border-t border-surface-border bg-surface-sidebar pb-[env(safe-area-inset-bottom)] lg:hidden"
    >
      {items.map((item) => {
        const active = isNavItemActive(item, pathname)
        return (
          <Link
            key={item.to}
            to={item.to}
            aria-current={active ? 'page' : undefined}
            className={`${slotClass} ${active ? 'text-primary-400' : 'text-text-muted'}`}
          >
            <NavIcon name={item.icon} className="h-6 w-6" />
            <span className="max-w-full truncate px-0.5">{item.label}</span>
            {item.to === '/tasks' && taskCount > 0 && <CountBadge count={taskCount} />}
          </Link>
        )
      })}
      <button
        type="button"
        onClick={onMore}
        aria-haspopup="dialog"
        aria-expanded={moreOpen}
        className={`${slotClass} ${moreActive ? 'text-primary-400' : 'text-text-muted'}`}
      >
        <NavIcon name="more" className="h-6 w-6" />
        <span>Więcej</span>
        {!tasksInBar && taskCount > 0 && <CountBadge count={taskCount} />}
      </button>
    </nav>
  )
})
