import { useEffect, useRef, useSyncExternalStore } from 'react'
import { useIsMutating } from '@tanstack/react-query'
import { useLocation } from 'react-router-dom'
import { useRegisterSW } from 'virtual:pwa-register/react'
import { PWA_UPDATE_SETTINGS } from '../constants'
import { activateWaitingWorker, fetchServedEntry, runningEntry } from '../services/appVersion'
import { hasUnsavedWork, subscribeUnsavedWork } from '../services/unsavedWork'
import { UpdateRequiredDialog } from './update/UpdateRequiredDialog'
import { UpdateWaitingBar } from './update/UpdateWaitingBar'
import { useVersionStatus } from './update/useVersionStatus'

/** Makes people on an old build refresh: a window that cannot be closed, or a bar while they have unsaved work.
 * Nothing ever reloads a page on its own. */
export function PwaUpdatePrompt() {
  const { pathname } = useLocation()
  const registrationRef = useRef<ServiceWorkerRegistration>(undefined)
  const {
    needRefresh: [needRefresh],
  } = useRegisterSW({
    // Called when a new worker takes over, also because of another tab; the default would reload this one.
    onNeedReload() {},
    onRegisteredSW(_url, registration) {
      if (!registration) return
      registrationRef.current = registration

      setInterval(() => {
        registration.update().catch(() => {
          // A failed background check just means we'll try again next time.
        })
      }, PWA_UPDATE_SETTINGS.checkIntervalMs)
    },
  })
  const { status, check } = useVersionStatus(pathname)
  const hasUnsaved = useSyncExternalStore(subscribeUnsavedWork, hasUnsavedWork)
  // A save still on its way would be cut off by a reload, too.
  const isSaving = useIsMutating() > 0

  useEffect(() => {
    if (!needRefresh) return
    check()
    // A worker waiting behind a page that is already current is switched on quietly.
    void fetchServedEntry()
      .then((served) => {
        if (served && served === runningEntry()) activateWaitingWorker(registrationRef.current)
      })
      .catch(() => {})
  }, [needRefresh, check])

  if (status !== 'stale') return null

  const isBusy = PWA_UPDATE_SETTINGS.deferWhileUnsaved && (hasUnsaved || isSaving)
  return isBusy ? <UpdateWaitingBar /> : <UpdateRequiredDialog />
}
