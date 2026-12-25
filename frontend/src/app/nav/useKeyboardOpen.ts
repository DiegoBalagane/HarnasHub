import { useEffect, useState } from 'react'
import { KEYBOARD_MIN_HEIGHT_PX } from '../../constants'

const textEntry =
  'textarea, input:not([type="checkbox"], [type="radio"], [type="range"], [type="color"], [type="file"], [type="button"], [type="submit"])'

/** True while the on-screen keyboard is (most likely) open, so fixed bars can get out of the way. */
export function useKeyboardOpen(): boolean {
  const [open, setOpen] = useState(false)

  useEffect(() => {
    const viewport = window.visualViewport

    function update() {
      const shrunk = viewport
        ? window.innerHeight - viewport.height * viewport.scale > KEYBOARD_MIN_HEIGHT_PX
        : false
      // Some mobile browsers resize the whole window instead, so a focused field on touch also counts.
      const typing =
        !!window.matchMedia?.('(pointer: coarse)').matches && !!document.activeElement?.matches(textEntry)
      setOpen(shrunk || typing)
    }
    const deferred = () => setTimeout(update, 0)

    viewport?.addEventListener('resize', update)
    document.addEventListener('focusin', update)
    document.addEventListener('focusout', deferred)
    return () => {
      viewport?.removeEventListener('resize', update)
      document.removeEventListener('focusin', update)
      document.removeEventListener('focusout', deferred)
    }
  }, [])

  return open
}
