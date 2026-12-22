import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { insightRatingsApi, type RateInsightInput } from '../../../services/insightRatingsApi'

/** Coach feedback of one match with its mutations; pass enabled=false for users who may not rate. */
export function useInsightRatings(matchResultId: string, enabled: boolean) {
  const queryClient = useQueryClient()
  const queryKey = ['match-analysis', matchResultId, 'insight-ratings']
  const refresh = () => queryClient.invalidateQueries({ queryKey })

  const query = useQuery({ queryKey, queryFn: () => insightRatingsApi.get(matchResultId), enabled })
  const rate = useMutation({
    mutationFn: (input: RateInsightInput) => insightRatingsApi.rate(matchResultId, input),
    onSuccess: refresh,
  })
  const addMissed = useMutation({
    mutationFn: ({ text, importance }: { text: string; importance: number | null }) =>
      insightRatingsApi.addMissed(matchResultId, text, importance),
    onSuccess: refresh,
  })
  const remove = useMutation({
    mutationFn: (ratingId: string) => insightRatingsApi.remove(matchResultId, ratingId),
    onSuccess: refresh,
  })

  return { query, rate, addMissed, remove }
}
