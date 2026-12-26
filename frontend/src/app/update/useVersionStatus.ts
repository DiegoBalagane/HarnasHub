import { useCallback, useEffect, useRef, useState } from 'react'
import { PWA_UPDATE_SETTINGS, STORAGE_KEYS } from '../../constants'
import { fetchServedEntry, runningEntry, SERVER_RECONNECTED_EVENT } from '../../services/appVersion'

/** Whether the running build is the one the server ships; `unknown` until it could be asked. */
export type VersionStatus = 'unknown' | 'current' | 'stale'

/** Asks the server on start, on every navigation, when the tab or the network comes back, after the live connection
 * dropped, and on a slow interval as a backstop. Requests are spaced out; `check` asks for one more. */
export function useVersionStatus(pathname: string) {
  const [status, setStatus] = useState<VersionStatus>('unknown')
  const checkRef = useRef(() => {})

  useEffect(() => {
    const running = runningEntry()
    if (!running) return

    let disposed = false
    let inFlight = false
    let askedAgain = false
    let lastAt = 0
    let timer: ReturnType<typeof setTimeout> | undefined
    let jitter: ReturnType<typeof setTimeout> | undefined

    async function run() {
      inFlight = true
      lastAt = Date.now()
      try {
        const served = await fetchServedEntry()
        if (served && !disposed) {
          if (served === running) sessionStorage.removeItem(STORAGE_KEYS.updateAttempt)
          setStatus(served === running ? 'current' : 'stale')
        }
      } catch {
        // Offline or restarting: what is known stays, and a later trigger asks again.
      }
      inFlight = false
      if (askedAgain) {
        askedAgain = false
        check()
      }
    }

    function check() {
      if (disposed || timer !== undefined) return
      if (inFlight) {
        askedAgain = true
        return
      }
      const wait = lastAt + PWA_UPDATE_SETTINGS.minCheckGapMs - Date.now()
      if (wait <= 0) void run()
      else {
        timer = setTimeout(() => {
          timer = undefined
          void run()
        }, wait)
      }
    }

    function handleVisibility() {
      if (document.visibilityState === 'visible') check()
    }

    function handleReconnect() {
      clearTimeout(jitter)
      jitter = setTimeout(check, Math.random() * PWA_UPDATE_SETTINGS.reconnectJitterMs)
    }

    checkRef.current = check
    check()
    const interval = setInterval(check, PWA_UPDATE_SETTINGS.checkIntervalMs)
    document.addEventListener('visibilitychange', handleVisibility)
    window.addEventListener('online', check)
    window.addEventListener(SERVER_RECONNECTED_EVENT, handleReconnect)

    return () => {
      disposed = true
      clearTimeout(timer)
      clearTimeout(jitter)
      clearInterval(interval)
      document.removeEventListener('visibilitychange', handleVisibility)
      window.removeEventListener('online', check)
      window.removeEventListener(SERVER_RECONNECTED_EVENT, handleReconnect)
    }
  }, [])

  const firstPath = useRef(pathname)
  useEffect(() => {
    if (pathname === firstPath.current) return
    firstPath.current = pathname
    checkRef.current()
  }, [pathname])

  const check = useCallback(() => checkRef.current(), [])
  return { status, check }
}
