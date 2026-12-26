import { PWA_UPDATE_SETTINGS, STORAGE_KEYS } from '../constants'

/** Fired on `window` when the live connection comes back or is given up. */
export const SERVER_RECONNECTED_EVENT = 'harnashub:server-reconnected'

const ENTRY_SCRIPT = /<script\b[^>]*\bsrc="(\/assets\/[^"]+\.js)"/

/** The entry script this page runs; null on the dev server, which has no builds to compare. */
export function runningEntry(): string | null {
  return document.querySelector('script[type="module"][src^="/assets/"]')?.getAttribute('src') ?? null
}

/** The entry script the server ships now, or null for a page that has none (e.g. a maintenance notice).
 * Throws when the server cannot be asked. A plain fetch, so the service worker does not answer from its cache. */
export async function fetchServedEntry(signal?: AbortSignal): Promise<string | null> {
  const response = await fetch(PWA_UPDATE_SETTINGS.shellUrl, { cache: 'no-cache', signal })
  if (!response.ok) throw new Error(`Shell request failed: ${response.status}`)
  return ENTRY_SCRIPT.exec(await response.text())?.[1] ?? null
}

/** Makes a waiting service worker take over, without reloading any tab. */
export function activateWaitingWorker(registration: ServiceWorkerRegistration | undefined) {
  registration?.waiting?.postMessage({ type: 'SKIP_WAITING' })
}

async function switchWorker() {
  const registration = await navigator.serviceWorker?.getRegistration()
  if (!registration?.waiting) return

  await new Promise<void>((resolve) => {
    const timer = setTimeout(resolve, PWA_UPDATE_SETTINGS.workerSwitchTimeoutMs)
    navigator.serviceWorker.addEventListener(
      'controllerchange',
      () => {
        clearTimeout(timer)
        resolve()
      },
      { once: true },
    )
    activateWaitingWorker(registration)
  })
}

/** Reloads this tab into the build the server ships. Throws, leaving the page alone, when that build cannot be fetched. */
export async function loadLatestVersion(): Promise<void> {
  const signal = AbortSignal.timeout(PWA_UPDATE_SETTINGS.refreshTimeoutMs)
  const entry = await fetchServedEntry(signal)
  if (!entry || !(await fetch(entry, { cache: 'no-cache', signal })).ok) {
    throw new Error('The new version cannot be fetched')
  }

  sessionStorage.setItem(STORAGE_KEYS.updateAttempt, '1')
  // Without the cached page, a slow network has to deliver the new one instead of falling back to the old one.
  if ('caches' in window) await caches.delete(PWA_UPDATE_SETTINGS.shellCacheName)
  await switchWorker()
  window.location.reload()
}
