import { useQuery } from '@tanstack/react-query'
import { matchSummaryApi } from '../../../services/matchSummaryApi'

/** The rule-based summary of one match; pass enabled=false for users who may not see it. */
export function useMatchSummary(matchResultId: string, enabled: boolean) {
  return useQuery({
    queryKey: ['match-analysis', matchResultId, 'summary'],
    queryFn: () => matchSummaryApi.get(matchResultId),
    enabled,
    retry: false,
  })
}
