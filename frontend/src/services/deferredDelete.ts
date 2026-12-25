import { useQueryClient, type QueryKey } from '@tanstack/react-query'
import { create } from 'zustand'
import { UI_TIMINGS } from '../constants'
import { toast } from '../components/ui/toastStore'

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

interface DeferredDeleteOptions {
  remove: (id: string) => Promise<unknown>
  invalidate: QueryKey[]
  errorMessage: string
}

/** Delete with "Cofnij": the item disappears at once and the request is sent only after the undo window. */
export function useDeferredDelete({ remove, invalidate, errorMessage }: DeferredDeleteOptions) {
  const queryClient = useQueryClient()

  return (id: string, message: string) => {
    setHidden(id, true)
    const timer = setTimeout(async () => {
      try {
        await remove(id)
        await Promise.all(invalidate.map((queryKey) => queryClient.invalidateQueries({ queryKey })))
      } catch {
        toast(errorMessage, { tone: 'error' })
      }
      setHidden(id, false)
    }, UI_TIMINGS.undoToastMs)

    toast(message, {
      onUndo: () => {
        clearTimeout(timer)
        setHidden(id, false)
      },
    })
  }
}
