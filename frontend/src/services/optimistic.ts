import { hashKey, useMutation, useQueryClient, type QueryClient, type QueryKey } from '@tanstack/react-query'
import { toast } from '../components/ui/toastStore'

/** How one cached query shows a change before the server confirms it. */
export interface OptimisticPatch {
  /** Prefix of every cached query to patch. */
  queryKey: QueryKey
  /** Returns the cached data with the change applied. */
  apply: (data: never) => unknown
  /** Returns `current` with only the changed part taken back from `base` (the last confirmed data). */
  restore: (current: never, base: never) => unknown
}

interface OptimisticOptions<TVars> {
  /** Name of the operation; requests sharing it run one after another, so the last click wins. */
  name: string
  mutationFn: (vars: TVars) => Promise<unknown>
  /** Identifies the thing being changed, so a failure never undoes a newer click or another item. */
  itemId: (vars: TVars) => string
  patches: (vars: TVars) => OptimisticPatch[]
  /** Queries refetched once nothing is left in flight for the item. */
  invalidate: QueryKey[]
  errorMessage: string
}

interface ItemState {
  pending: number
  latest: number
  confirmed: Map<string, unknown>
}

const itemsByClient = new WeakMap<QueryClient, Map<string, ItemState>>()

function itemState(queryClient: QueryClient, key: string): ItemState {
  const items = itemsByClient.get(queryClient) ?? new Map<string, ItemState>()
  itemsByClient.set(queryClient, items)
  const state = items.get(key) ?? { pending: 0, latest: 0, confirmed: new Map<string, unknown>() }
  items.set(key, state)
  return state
}

/** Mutation that shows its result at once and, if the server refuses, restores what was there and says so. */
export function useOptimisticMutation<TVars>({
  name,
  mutationFn,
  itemId,
  patches,
  invalidate,
  errorMessage,
}: OptimisticOptions<TVars>) {
  const queryClient = useQueryClient()
  const keyOf = (vars: TVars) => `${name}:${itemId(vars)}`

  return useMutation({
    mutationKey: ['optimistic', name],
    scope: { id: name },
    mutationFn,
    onMutate: async (vars: TVars) => {
      const item = itemState(queryClient, keyOf(vars))
      const seq = ++item.latest
      item.pending += 1
      const applied = new Map<string, unknown>()

      for (const patch of patches(vars)) {
        await queryClient.cancelQueries({ queryKey: patch.queryKey })
        for (const [queryKey, data] of queryClient.getQueriesData({ queryKey: patch.queryKey })) {
          if (data === undefined) continue
          const hash = hashKey(queryKey)
          if (!item.confirmed.has(hash)) item.confirmed.set(hash, data)
          const next = patch.apply(data as never)
          applied.set(hash, next)
          queryClient.setQueryData(queryKey, next)
        }
      }

      return { seq, applied }
    },
    onSuccess: (_data, vars, context) => {
      const item = itemState(queryClient, keyOf(vars))
      context?.applied.forEach((data, hash) => item.confirmed.set(hash, data))
    },
    onError: (_error, vars, context) => {
      const item = itemState(queryClient, keyOf(vars))
      toast(errorMessage, { tone: 'error' })
      if (context?.seq !== item.latest) return

      for (const patch of patches(vars)) {
        for (const [queryKey, current] of queryClient.getQueriesData({ queryKey: patch.queryKey })) {
          const base = item.confirmed.get(hashKey(queryKey))
          if (current === undefined || base === undefined) continue
          queryClient.setQueryData(queryKey, patch.restore(current as never, base as never))
        }
      }
    },
    onSettled: (_data, _error, vars) => {
      const item = itemState(queryClient, keyOf(vars))
      item.pending -= 1
      if (item.pending > 0) return

      itemsByClient.get(queryClient)?.delete(keyOf(vars))
      for (const queryKey of invalidate) void queryClient.invalidateQueries({ queryKey })
    },
  })
}
