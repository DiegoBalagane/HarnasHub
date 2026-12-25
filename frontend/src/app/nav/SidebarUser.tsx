import { memo } from 'react'
import { Menu } from '../../components/ui/Menu'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { Avatar } from './Avatar'

interface SidebarUserProps {
  collapsed: boolean
  onLogout: () => void
}

/** Bottom block of the sidebar: the avatar and name open a menu with settings and logout. */
export const SidebarUser = memo(function SidebarUser({ collapsed, onLogout }: SidebarUserProps) {
  const { displayName, inGameNickname, avatarUrl } = useAuthStore()
  const name = inGameNickname ? `${inGameNickname} (${displayName})` : displayName

  return (
    <div className="border-t border-surface-border p-2">
      <Menu
        label={`Konto: ${name ?? ''}`}
        side="top"
        align="start"
        triggerClassName={`flex min-h-11 w-full items-center gap-2 rounded-lg px-2 hover:bg-surface-raised ${collapsed ? 'justify-center' : ''}`}
        trigger={
          <>
            <Avatar url={avatarUrl} />
            {!collapsed && (
              <span className="min-w-0 flex-1 truncate text-left text-sm text-text">{name}</span>
            )}
          </>
        }
        items={[
          { label: 'Ustawienia', icon: 'settings', to: '/settings' },
          { label: 'Wyloguj', icon: 'logout', onSelect: onLogout },
        ]}
      />
    </div>
  )
})
