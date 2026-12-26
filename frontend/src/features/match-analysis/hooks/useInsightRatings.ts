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
    onSuccess: () => {
      // A verdict counts towards the ranking of every other match's summary.
      queryClient.invalidateQueries({
        queryKey: ['match-analysis'],
        predicate: (cached) => cached.queryKey[2] === 'summary',
      })
      return refresh()
    },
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

  const share = useMutation({
    mutationFn: ({ ratingId, shared }: { ratingId: string; shared: boolean }) =>
      insightRatingsApi.setShared(matchResultId, ratingId, shared),
    onSuccess: refresh,
  })

  return { query, rate, addMissed, remove, share }
}

/** The findings a coach shared for one match, as the players read them. */
export function useCoachNotes(matchResultId: string, enabled: boolean) {
  return useQuery({
    queryKey: ['match-analysis', matchResultId, 'coach-notes'],
    queryFn: () => insightRatingsApi.getCoachNotes(matchResultId),
    enabled,
  })
}
