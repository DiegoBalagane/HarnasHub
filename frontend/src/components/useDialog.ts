import { useEffect, useRef, useState, type RefObject } from 'react'

/** Open overlays, oldest first: only the last one reacts to Escape. */
const stack: symbol[] = []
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

    const id = Symbol('dialog')
    if (stack.length === 0) {
      previousOverflow = document.body.style.overflow
      document.body.style.overflow = 'hidden'
    }
    stack.push(id)

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key !== 'Escape' || stack.at(-1) !== id) return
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
      stack.splice(stack.indexOf(id), 1)
      if (stack.length === 0) document.body.style.overflow = previousOverflow
      if (typeof dialog.close === 'function') dialog.close()
      opener?.focus()
    }
  }, [ref, opener])
}
