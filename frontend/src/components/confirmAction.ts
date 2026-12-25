import { create } from 'zustand'

/** Text of a confirmation asked from an event handler. */
export interface ConfirmRequest {
  title: string
  message: string
  confirmLabel?: string
}

interface ConfirmState {
  request: (ConfirmRequest & { resolve: (confirmed: boolean) => void }) | null
}

/** The pending confirmation, rendered by `ConfirmHost`. */
export const useConfirmStore = create<ConfirmState>(() => ({ request: null }))

/** In-app replacement for `window.confirm`: resolves true only when the user confirms. */
export function confirmAction(request: ConfirmRequest): Promise<boolean> {
  useConfirmStore.getState().request?.resolve(false)
  return new Promise((resolve) => useConfirmStore.setState({ request: { ...request, resolve } }))
}
