import { Button } from '../components/ui/Button'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { Logo } from './nav/Logo'
import { PageOutlet } from './PageOutlet'

/** Plain top bar for visitors without team access (no session yet, or a Guest waiting for a role). */
export function GuestLayout({ onLogout }: { onLogout: () => void }) {
  const { isAuthenticated, displayName, inGameNickname } = useAuthStore()

  return (
    <div className="flex min-h-dvh flex-col">
      <header className="flex flex-wrap items-center justify-between gap-3 border-b border-surface-border px-4 py-2 sm:px-6">
        <Logo className="flex min-h-11 items-center text-lg" />
        {isAuthenticated && (
          <div className="flex min-w-0 items-center gap-3 text-sm">
            <span className="truncate text-text-muted">
              {inGameNickname ? `${inGameNickname} (${displayName})` : displayName}
            </span>
            <Button variant="ghost" onClick={onLogout}>
              Wyloguj
            </Button>
          </div>
        )}
      </header>

      <main className="mx-auto flex w-full max-w-[85rem] flex-1 flex-col gap-6 px-4 py-8 sm:px-6 sm:py-12">
        <PageOutlet />
      </main>
    </div>
  )
}
