import { useCallback, useState, type CSSProperties } from 'react'
import { useNavigate } from 'react-router-dom'
import { ListLimitNotice } from '../components/ListLimitNotice'
import { OfflineNotice } from '../components/OfflineNotice'
import { SIDEBAR_SETTINGS } from '../constants'
import { useIsGuest } from '../features/auth/hooks/useIsGuest'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { useSyncOwnNickname } from '../features/roster/hooks/useSyncOwnNickname'
import { GuestLayout } from './GuestLayout'
import { BottomNav } from './nav/BottomNav'
import { MobileDrawer } from './nav/MobileDrawer'
import { MobileTopBar } from './nav/MobileTopBar'
import { Sidebar } from './nav/Sidebar'
import { useSidebarCollapsed } from './nav/useSidebarCollapsed'
import { PageOutlet } from './PageOutlet'

/** Shared page chrome: sidebar on desktop, top and bottom bars on phones; a plain top bar for visitors and Guests. */
export function Layout() {
  const isAuthenticated = useAuthStore((state) => state.isAuthenticated)
  const clearSession = useAuthStore((state) => state.clearSession)
  const isGuest = useIsGuest()
  const navigate = useNavigate()
  const [collapsed, toggleCollapsed] = useSidebarCollapsed()
  const [moreOpen, setMoreOpen] = useState(false)
  const openMore = useCallback(() => setMoreOpen(true), [])
  const closeMore = useCallback(() => setMoreOpen(false), [])
  const handleLogout = useCallback(() => {
    clearSession()
    navigate('/login')
  }, [clearSession, navigate])

  useSyncOwnNickname()

  if (!isAuthenticated || isGuest) {
    return <GuestLayout onLogout={handleLogout} />
  }

  const sidebarWidth = collapsed ? SIDEBAR_SETTINGS.collapsedWidthPx : SIDEBAR_SETTINGS.expandedWidthPx
  const widthVar = { '--sidebar-w': `${sidebarWidth}px` } as CSSProperties

  return (
    <div className="min-h-dvh" style={widthVar}>
      <a
        href="#main"
        className="fixed top-2 left-2 z-50 -translate-y-20 rounded-lg bg-primary-500 px-4 py-3 text-sm font-medium text-primary-950 focus:translate-y-0"
      >
        Przejdź do treści
      </a>

      <aside className="fixed inset-y-0 left-0 z-30 hidden w-(--sidebar-w) border-r border-surface-border bg-surface-sidebar lg:block">
        <Sidebar collapsed={collapsed} onLogout={handleLogout} onToggleCollapsed={toggleCollapsed} />
      </aside>

      <MobileTopBar />

      <div className="flex min-w-0 flex-col lg:pl-(--sidebar-w)">
        <main
          id="main"
          tabIndex={-1}
          className="mx-auto flex w-full max-w-[85rem] min-w-0 flex-col gap-4 px-4 pt-4 pb-[calc(var(--bottom-offset)+1rem)] outline-none sm:px-6 lg:gap-6 lg:px-8 lg:py-8"
        >
          <OfflineNotice />
          <ListLimitNotice />
          <PageOutlet />
        </main>
      </div>

      <BottomNav onMore={openMore} moreOpen={moreOpen} />
      <MobileDrawer open={moreOpen} onClose={closeMore} onLogout={handleLogout} />
    </div>
  )
}
