import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { MapName } from '../../../services/nadesApi'
import type { MapSide } from '../../../services/mapStrategyApi'
import {
  tacticsApi,
  type CreateTacticPayload,
  type EconomyType,
  type UpdateTacticPayload,
} from '../../../services/tacticsApi'

/** Fetches saved tactics, optionally filtered by map, side and/or economy. */
export function useTactics(filters: { mapName?: MapName; side?: MapSide; economy?: EconomyType }) {
  return useQuery({
    queryKey: ['tactics', filters],
    queryFn: () => tacticsApi.getTactics(filters),
  })
}

/** Fetches one tactic with its players and steps. */
export function useTacticDetail(tacticId: string | null) {
  return useQuery({
    queryKey: ['tactics', 'detail', tacticId],
    queryFn: () => tacticsApi.getTacticDetail(tacticId!),
    enabled: tacticId !== null,
  })
}

/** Creates a tactic and refreshes the list. */
export function useCreateTactic() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: CreateTacticPayload) => tacticsApi.createTactic(payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tactics'] })
    },
  })
}

/** Saves a tactic's metadata, players and steps in one call. */
export function useUpdateTactic(tacticId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: UpdateTacticPayload) => tacticsApi.updateTactic(tacticId, payload),
    onSuccess: (saved) => {
      // At once, so the editor never falls back to the copy from before the save.
      queryClient.setQueryData(['tactics', 'detail', tacticId], saved)
      queryClient.invalidateQueries({ queryKey: ['tactics'] })
    },
  })
}

/** Deletes a tactic and refreshes the list. */
export function useDeleteTactic() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (tacticId: string) => tacticsApi.deleteTactic(tacticId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tactics'] })
    },
  })
}

/** What saved tactics ask of the signed-in member. */
export function useMyTacticTasks(mapName?: MapName) {
  return useQuery({
    // Under 'tactics', so a saved tactic refreshes it.
    queryKey: ['tactics', 'mine', mapName ?? null],
    queryFn: () => tacticsApi.getMyTasks(mapName),
  })
}
