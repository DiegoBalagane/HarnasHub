import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { STEAM_BANNER_SNOOZE_MS, STORAGE_KEYS } from '../../../constants'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster } from '../hooks/useRoster'
import { playsMatches } from '../labels'
import { useSteamConnect } from '../hooks/useSteamLink'

/** Dashboard reminder for a player with no Steam account connected; nothing shows until the roster has loaded. */
export function SteamConnectBanner() {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const me = roster?.find((member) => member.id === userId)

  if (!me || me.steamId64 || !playsMatches(me)) {
    return null
  }

  return <Reminder key={me.id} userId={me.id} />
}

/** The banner itself; "Później" hides it on this device for this user for a week. */
function Reminder({ userId }: { userId: string }) {
  const storageKey = STORAGE_KEYS.steamBannerSnoozedUntil(userId)
  const [isSnoozed, setSnoozed] = useState(() => Number(localStorage.getItem(storageKey)) > Date.now())
  const { connect, isRedirecting, error } = useSteamConnect()

  if (isSnoozed) {
    return null
  }

  function snooze() {
    localStorage.setItem(storageKey, String(Date.now() + STEAM_BANNER_SNOOZE_MS))
    setSnoozed(true)
  }

  return (
    <section
      aria-label="Połącz konto Steam"
      className="flex flex-col gap-3 rounded-xl bg-surface-card p-4 sm:flex-row sm:items-center sm:justify-between"
    >
      <div className="flex flex-col gap-1">
        <p className="text-sm text-text">
          Połącz konto Steam, aby Twoje statystyki z demek trafiały do Ciebie automatycznie.
        </p>
        {error && (
          <p role="alert" className="text-sm text-danger-400">
            {error.message}
          </p>
        )}
      </div>
      <div className="flex shrink-0 gap-2">
        <Button size="sm" disabled={isRedirecting} onClick={connect}>
          {isRedirecting ? 'Przekierowuję do Steam…' : 'Połącz ze Steam'}
        </Button>
        <Button size="sm" variant="ghost" onClick={snooze}>
          Później
        </Button>
      </div>
    </section>
  )
}
