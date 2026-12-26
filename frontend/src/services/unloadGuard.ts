let holds = 0

function warnBeforeUnload(event: BeforeUnloadEvent) {
  event.preventDefault()
  event.returnValue = ''
}

/** Makes the browser ask before the page is left or refreshed until the returned release function is called. */
export function holdUnload(): () => void {
  if (holds++ === 0) window.addEventListener('beforeunload', warnBeforeUnload)

  let released = false
  return () => {
    if (released) return
    released = true
    if (--holds === 0) window.removeEventListener('beforeunload', warnBeforeUnload)
  }
}
