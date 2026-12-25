import { memo } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { NavIcon } from './NavIcon'
import { isNavItemActive, navSections } from './navItems'

interface SidebarNavProps {
  collapsed: boolean
}

/** Desktop navigation groups; collapses to an icon-only column with title tooltips. */
export const SidebarNav = memo(function SidebarNav({ collapsed }: SidebarNavProps) {
  const { pathname } = useLocation()
  const isManager = useAuthStore((state) => state.role === 'Manager')
  const visibleSections = navSections.filter((section) => !section.managerOnly || isManager)

  return (
    <nav aria-label="Menu główne" className="flex flex-col px-2 py-2 [@media(max-height:639px)]:py-1">
      {visibleSections.map((section, index) => (
        <div
          key={index}
          className={`flex flex-col gap-0.5 py-2 [@media(max-height:639px)]:gap-0 [@media(max-height:639px)]:py-0.5 ${index > 0 ? 'border-t border-surface-border' : ''}`}
        >
          {section.label && !collapsed && (
            <p className="px-3 pb-1 text-xs font-medium text-text-subtle [@media(max-height:639px)]:hidden">
              {section.label}
            </p>
          )}

          {section.items.map((item) => {
            const active = isNavItemActive(item, pathname)
            return (
              <Link
                key={item.to}
                to={item.to}
                title={collapsed ? item.label : undefined}
                aria-label={collapsed ? item.label : undefined}
                aria-current={active ? 'page' : undefined}
                className={`flex h-11 shrink-0 items-center gap-3 rounded-lg px-3 text-sm font-medium transition-colors [@media(max-height:759px)]:h-9 [@media(max-height:639px)]:h-8 ${
                  collapsed ? 'justify-center' : ''
                } ${active ? 'bg-primary-500/15 text-primary-300' : 'text-text-muted hover:bg-surface-raised hover:text-text'}`}
              >
                <NavIcon name={item.icon} />
                {!collapsed && <span className="truncate">{item.label}</span>}
              </Link>
            )
          })}
        </div>
      ))}
    </nav>
  )
})
