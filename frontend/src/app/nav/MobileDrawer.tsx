import { useEffect, useRef } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { Sheet } from '../../components/ui/Sheet'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { NavIcon } from './NavIcon'
import { bottomNavItems, isNavItemActive, navSections, type NavItem } from './navItems'

interface MobileDrawerProps {
  open: boolean
  onClose: () => void
  onLogout: () => void
}

const rowClass = 'flex min-h-12 w-full items-center gap-3 rounded-lg px-3 text-base hover:bg-surface-raised'
const settingsItem: NavItem = { to: '/settings', label: 'Ustawienia', icon: 'settings' }

/** The "Więcej" sheet of the bottom bar: every page not on the bar, settings and logout; closes on route change. */
export function MobileDrawer({ open, onClose, onLogout }: MobileDrawerProps) {
  const onCloseRef = useRef(onClose)
  const { pathname } = useLocation()
  const isManager = useAuthStore((state) => state.role === 'Manager')
  const isCoach = useIsCoachOrManager()

  useEffect(() => {
    onCloseRef.current = onClose
  }, [onClose])

  useEffect(() => {
    onCloseRef.current()
  }, [pathname])

  if (!open) return null

  const onBar = new Set(bottomNavItems(isCoach).map((item) => item.to))
  const items = navSections
    .filter((section) => !section.managerOnly || isManager)
    .flatMap((section) => section.items)
    .filter((item) => !onBar.has(item.to))

  return (
    <Sheet title="Menu" onClose={onClose} closeLabel="Zamknij menu">
      <nav aria-label="Pozostałe strony" className="flex flex-col gap-1">
        {[...items, settingsItem].map((item) => {
          const active = isNavItemActive(item, pathname)
          return (
            <Link
              key={item.to}
              to={item.to}
              onClick={onClose}
              aria-current={active ? 'page' : undefined}
              className={`${rowClass} ${active ? 'bg-primary-500/15 text-primary-300' : 'text-text'}`}
            >
              <NavIcon name={item.icon} />
              {item.label}
            </Link>
          )
        })}
        <button type="button" onClick={onLogout} className={`${rowClass} text-text-muted`}>
          <NavIcon name="logout" />
          Wyloguj
        </button>
      </nav>
    </Sheet>
  )
}
