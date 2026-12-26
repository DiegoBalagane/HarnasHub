import { isUnloadHeld, subscribeUnload } from './unloadGuard'

const claims = new Set<symbol>()
const listeners = new Set<() => void>()

const notify = () => listeners.forEach((listener) => listener())

/** Records work a reload would throw away (a changed form) until the returned release function is called. */
export function claimUnsaved(): () => void {
  const claim = Symbol()
  claims.add(claim)
  notify()
  return () => {
    if (claims.delete(claim)) notify()
  }
}

/** Whether reloading now would lose something: a changed form or an upload in flight. */
export function hasUnsavedWork(): boolean {
  return claims.size > 0 || isUnloadHeld()
}

/** Calls `listener` whenever {@link hasUnsavedWork} may have changed. */
export function subscribeUnsavedWork(listener: () => void): () => void {
  listeners.add(listener)
  const unsubscribeUnload = subscribeUnload(listener)
  return () => {
    listeners.delete(listener)
    unsubscribeUnload()
  }
}
