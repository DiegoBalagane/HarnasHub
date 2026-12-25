import { create } from 'zustand'
import { UI_TIMINGS } from '../../constants'

/** Colour and icon of a toast. */
export type ToastTone = 'info' | 'success' | 'error'

/** A queued message, optionally offering to undo what was just done. */
export interface ToastMessage {
  id: number
  message: string
  tone: ToastTone
  onUndo?: () => void
}

interface ToastState {
  toasts: ToastMessage[]
  dismiss: (id: number) => void
}

/** Queue of visible toasts. */
export const useToastStore = create<ToastState>((set) => ({
  toasts: [],
  dismiss: (id) => set((state) => ({ toasts: state.toasts.filter((item) => item.id !== id) })),
}))

let nextId = 0

/** Shows a short message (5 s, 8 s with `onUndo`); at most three stay on screen. */
export function toast(message: string, options: { tone?: ToastTone; onUndo?: () => void } = {}): number {
  const id = ++nextId
  const item: ToastMessage = { id, message, tone: options.tone ?? 'info', onUndo: options.onUndo }
  useToastStore.setState((state) => ({ toasts: [...state.toasts, item].slice(-UI_TIMINGS.maxToasts) }))
  setTimeout(
    () => useToastStore.getState().dismiss(id),
    item.onUndo ? UI_TIMINGS.undoToastMs : UI_TIMINGS.toastMs,
  )
  return id
}
