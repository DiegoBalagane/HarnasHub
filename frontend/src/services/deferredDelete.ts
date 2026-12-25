import { useQueryClient, type QueryKey } from '@tanstack/react-query'
import { create } from 'zustand'
import { UI_TIMINGS } from '../constants'
import { toast, useToastStore } from '../components/ui/toastStore'

/** Ids hidden from lists while their delete can still be undone. */
export const useHiddenIds = create<{ ids: ReadonlySet<string> }>(() => ({ ids: new Set<string>() }))

function setHidden(id: string, hidden: boolean) {
  useHiddenIds.setState((state) => {
    const ids = new Set(state.ids)
    if (hidden) ids.add(id)
    else ids.delete(id)
    return { ids }
  })
}

/** Deletes still inside their undo window. */
const waiting = new Set<() => void>()

/** Sends them all now: a closed or backgrounded app may never run their timers. */
function sendWaiting() {
  for (const send of [...waiting]) send()
}

window.addEventListener('pagehide', sendWaiting)
document.addEventListener('visibilitychange', () => {
  if (document.visibilityState === 'hidden') sendWaiting()
})

interface DeferredDeleteOptions {
  remove: (id: string) => Promise<unknown>
  invalidate: QueryKey[]
  errorMessage: string
}

/** Delete with "Cofnij": hidden at once, sent after the undo window or as soon as the page is left. */
export function useDeferredDelete({ remove, invalidate, errorMessage }: DeferredDeleteOptions) {
  const queryClient = useQueryClient()

  return (id: string, message: string) => {
    setHidden(id, true)
    const send = async () => {
      cancel()
      useToastStore.getState().dismiss(toastId)
      try {
        await remove(id)
        await Promise.all(invalidate.map((queryKey) => queryClient.invalidateQueries({ queryKey })))
      } catch {
        toast(errorMessage, { tone: 'error' })
      }
      setHidden(id, false)
    }
    const timer = setTimeout(send, UI_TIMINGS.undoToastMs)
    const cancel = () => {
      clearTimeout(timer)
      waiting.delete(send)
    }
    waiting.add(send)

    const toastId = toast(message, {
      onUndo: () => {
        cancel()
        setHidden(id, false)
      },
    })
  }
}
