import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { goalsApi, type SetGoalPayload } from '../../../services/goalsApi'

/** Goals of one player with their progress; null is the signed-in member. */
export function useGoals(userId: string | null) {
  // Under 'stats', so a newly added match refreshes the progress.
  return useQuery({ queryKey: ['stats', 'goals', userId], queryFn: () => goalsApi.getGoals(userId) })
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
