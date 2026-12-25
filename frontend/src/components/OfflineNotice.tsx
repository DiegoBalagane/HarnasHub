import { useSyncExternalStore } from 'react'
import { Icon } from './ui/Icon'

function subscribe(onChange: () => void): () => void {
  window.addEventListener('online', onChange)
  window.addEventListener('offline', onChange)
  return () => {
    window.removeEventListener('online', onChange)
    window.removeEventListener('offline', onChange)
  }
}

/** Banner shown while the device has no network; cached data stays on screen. */
export function OfflineNotice() {
  const online = useSyncExternalStore(
    subscribe,
    () => navigator.onLine,
    () => true,
  )
  if (online) return null

  return (
    <div
      role="status"
      className="flex items-center gap-3 rounded-xl bg-warning-500/15 px-4 py-3 text-sm text-warning-300"
    >
      <Icon name="offline" />
      Brak połączenia. Pokazuję ostatnie dane.
    </div>
  )
}
