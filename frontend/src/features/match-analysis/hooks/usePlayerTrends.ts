import { useQuery } from '@tanstack/react-query'
import { playerTrendsApi } from '../../../services/playerTrendsApi'

/** Metric trends of the match's players; pass enabled=false for users who may not see them. */
export function usePlayerTrends(matchResultId: string, enabled: boolean) {
  return useQuery({
    queryKey: ['match-analysis', matchResultId, 'trends'],
    queryFn: () => playerTrendsApi.get(matchResultId),
    enabled,
    retry: false,
  })
}
