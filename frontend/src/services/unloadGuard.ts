let holds = 0
const listeners = new Set<() => void>()

const notify = () => listeners.forEach((listener) => listener())

function warnBeforeUnload(event: BeforeUnloadEvent) {
  event.preventDefault()
  event.returnValue = ''
}

/** Makes the browser ask before the page is left or refreshed until the returned release function is called. */
export function holdUnload(): () => void {
  if (holds++ === 0) window.addEventListener('beforeunload', warnBeforeUnload)
  notify()

  let released = false
  return () => {
    if (released) return
    released = true
    if (--holds === 0) window.removeEventListener('beforeunload', warnBeforeUnload)
    notify()
  }
}

/** Whether something (an upload, a running job) currently asks to keep the page alive. */
export function isUnloadHeld(): boolean {
  return holds > 0
}

/** Calls `listener` whenever a hold is taken or released. */
export function subscribeUnload(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}
