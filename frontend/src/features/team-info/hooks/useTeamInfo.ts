import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useOptimisticMutation } from '../../../services/optimistic'
import { teamInfoApi, type TeamInfoEntry, type TeamInfoPayload } from '../../../services/teamInfoApi'

const queryKey = ['team-info']

/** Every team info entry, ordered by category and manual order. */
export function useTeamInfo() {
  return useQuery({ queryKey, queryFn: teamInfoApi.list })
}

/** Creates an entry (Coach/Manager) and refreshes the list. */
export function useCreateTeamInfo() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (payload: TeamInfoPayload) => teamInfoApi.create(payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}

/** Edits an entry (Coach/Manager) and refreshes the list. */
export function useUpdateTeamInfo() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: TeamInfoPayload }) =>
      teamInfoApi.update(id, payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}

/** Deletes an entry (Coach/Manager) and refreshes the list. */
export function useDeleteTeamInfo() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => teamInfoApi.remove(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  })
}

/** Saves a new order for one category's entries (Coach/Manager): shown at once, rolled back if it fails. */
export function useReorderTeamInfo() {
  return useOptimisticMutation<string[]>({
    name: 'team-info-order',
    mutationFn: (orderedIds) => teamInfoApi.reorder(orderedIds),
    itemId: () => 'order',
    patches: (orderedIds) => [
      {
        queryKey,
        apply: (entries: TeamInfoEntry[]) => reorderEntries(entries, orderedIds),
        restore: (_current: TeamInfoEntry[], base: TeamInfoEntry[]) => base,
      },
    ],
    invalidate: [queryKey],
    errorMessage: 'Nie udało się zmienić kolejności. Przywrócono poprzednią.',
  })
}

/** Puts the listed entries in the given order, in the places they already occupy. */
function reorderEntries(entries: TeamInfoEntry[], orderedIds: string[]): TeamInfoEntry[] {
  const moved = orderedIds.flatMap((id) => entries.filter((entry) => entry.id === id))
  let next = 0
  return entries.map((entry) => (orderedIds.includes(entry.id) ? moved[next++] : entry))
}
