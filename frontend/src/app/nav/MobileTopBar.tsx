import { Link, useLocation } from 'react-router-dom'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { Avatar } from './Avatar'
import { Logo } from './Logo'
import { pageTitle } from './navItems'

/** Slim top bar below the lg breakpoint: logo, current page and the avatar leading to settings. */
export function MobileTopBar() {
  const { pathname } = useLocation()
  const avatarUrl = useAuthStore((state) => state.avatarUrl)

  return (
    <header className="sticky top-0 z-30 border-b border-surface-border bg-surface-sidebar pt-[env(safe-area-inset-top)] lg:hidden">
      <div className="flex h-12 items-center gap-2 px-2">
        <Logo compact className="flex h-11 w-11 items-center justify-center rounded-lg text-xl" />
        <span className="min-w-0 flex-1 truncate text-base font-semibold">{pageTitle(pathname)}</span>
        <Link
          to="/settings"
          aria-label="Ustawienia"
          className="flex h-11 w-11 items-center justify-center rounded-lg"
        >
          <Avatar url={avatarUrl} />
        </Link>
      </div>
    </header>
  )
}
