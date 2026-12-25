import { memo } from 'react'
import { Logo } from './Logo'
import { NavIcon } from './NavIcon'
import { SidebarNav } from './SidebarNav'
import { SidebarUser } from './SidebarUser'

interface SidebarProps {
  collapsed: boolean
  onLogout: () => void
  onToggleCollapsed: () => void
}

/** Content of the fixed desktop rail: logo, navigation, collapse toggle and the account menu. */
export const Sidebar = memo(function Sidebar({ collapsed, onLogout, onToggleCollapsed }: SidebarProps) {
  const toggleLabel = collapsed ? 'Rozwiń menu' : 'Zwiń menu'

  return (
    <div className="flex h-full flex-col">
      <div
        className={`flex h-14 shrink-0 items-center [@media(max-height:639px)]:h-10 border-b border-surface-border px-4 ${collapsed ? 'justify-center' : ''}`}
      >
        <Logo className="text-xl" compact={collapsed} />
      </div>

      <div className="min-h-0 flex-1 overflow-y-auto">
        <SidebarNav collapsed={collapsed} />
      </div>

      <button
        type="button"
        onClick={onToggleCollapsed}
        title={toggleLabel}
        aria-label={toggleLabel}
        className={`mx-2 mb-1 flex min-h-11 shrink-0 items-center gap-3 rounded-lg px-3 text-sm text-text-subtle transition-colors hover:bg-surface-raised hover:text-text [@media(max-height:759px)]:min-h-9 [@media(max-height:639px)]:mb-0 ${collapsed ? 'justify-center' : ''}`}
      >
        <NavIcon name={collapsed ? 'chevronRight' : 'chevronLeft'} />
        {!collapsed && <span>Zwiń</span>}
      </button>

      <SidebarUser collapsed={collapsed} onLogout={onLogout} />
    </div>
  )
})
