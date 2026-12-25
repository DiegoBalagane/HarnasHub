import { useSyncExternalStore } from 'react'

/** Open dialogs, oldest first: only the last one reacts to Escape and hosts the toasts. */
const stack: HTMLDialogElement[] = []
const listeners = new Set<() => void>()

/** Registers an opened dialog; returns a function that removes it. */
export function pushDialog(dialog: HTMLDialogElement): () => void {
  stack.push(dialog)
  listeners.forEach((listener) => listener())
  return () => {
    stack.splice(stack.lastIndexOf(dialog), 1)
    listeners.forEach((listener) => listener())
  }
}

/** The dialog on top, if any. */
export function topDialog(): HTMLDialogElement | null {
  return stack.at(-1) ?? null
}

/** Number of open dialogs. */
export function dialogCount(): number {
  return stack.length
}

function subscribe(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

/** Re-renders when the dialog on top changes. */
export function useTopDialog(): HTMLDialogElement | null {
  return useSyncExternalStore(subscribe, topDialog, () => null)
}
