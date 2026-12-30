import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query'
import { goalsApi, type SetGoalPayload } from '../../../services/goalsApi'

// Under 'stats', so a newly added match refreshes the progress.
const goalsQuery = (userId: string | null) => ({
  queryKey: ['stats', 'goals', userId],
  queryFn: () => goalsApi.getGoals(userId),
})

/** Goals of one player with their progress; null is the signed-in member. */
export function useGoals(userId: string | null) {
  return useQuery(goalsQuery(userId))
}

/** Goals of several players at once, in the order of the ids. */
export function useTeamGoals(userIds: string[]) {
  return useQueries({ queries: userIds.map(goalsQuery) })
}

/** Sets or replaces the goal of one statistic. */
export function useSetGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: SetGoalPayload) => goalsApi.setGoal(payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['stats', 'goals'] }),
  })
}

/** Removes a goal. */
export function useDeleteGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (goalId: string) => goalsApi.deleteGoal(goalId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['stats', 'goals'] }),
  })
}
