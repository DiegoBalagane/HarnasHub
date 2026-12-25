import { useEffect, useRef, useState, type RefObject } from 'react'
import { dialogCount, pushDialog, topDialog } from './dialogStack'

let previousOverflow = ''

/** Runs a native `<dialog>` as a modal: focus moves in and back, the page stops scrolling, Escape asks to close. */
export function useDialog(ref: RefObject<HTMLDialogElement | null>, onEscape: () => void) {
  // Captured during the first render, before anything inside the dialog can take focus.
  const [opener] = useState(() => document.activeElement as HTMLElement | null)
  const onEscapeRef = useRef(onEscape)

  useEffect(() => {
    onEscapeRef.current = onEscape
  })

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return

    if (typeof dialog.showModal !== 'function') dialog.setAttribute('open', '')
    else if (!dialog.open) dialog.showModal()
    dialog.querySelector<HTMLElement>('[data-dialog-panel]')?.focus()

    if (dialogCount() === 0) {
      previousOverflow = document.body.style.overflow
      document.body.style.overflow = 'hidden'
    }
    const remove = pushDialog(dialog)

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key !== 'Escape' || topDialog() !== dialog) return
      // Stops the browser from closing the dialog on its own: the caller decides.
      event.preventDefault()
      onEscapeRef.current()
    }
    const handleCancel = (event: Event) => event.preventDefault()
    document.addEventListener('keydown', handleKeyDown)
    dialog.addEventListener('cancel', handleCancel)

    return () => {
      document.removeEventListener('keydown', handleKeyDown)
      dialog.removeEventListener('cancel', handleCancel)
      remove()
      if (dialogCount() === 0) document.body.style.overflow = previousOverflow
      if (typeof dialog.close === 'function') dialog.close()
      opener?.focus()
    }
  }, [ref, opener])
}
