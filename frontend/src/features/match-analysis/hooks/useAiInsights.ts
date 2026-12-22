import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'
import { aiInsightsApi, type AiInsightReport } from '../../../services/aiInsightsApi'
import { useBackgroundJob } from '../../jobs/hooks/useBackgroundJob'

/** Stored AI findings of one match plus the background job that generates them; pass enabled=false for users who may not see them. */
export function useAiInsights(matchResultId: string, enabled: boolean) {
  const queryClient = useQueryClient()
  const query = useQuery({
    queryKey: ['match-analysis', matchResultId, 'ai-insights'],
    queryFn: () => aiInsightsApi.get(matchResultId),
    enabled,
    retry: false,
  })

  const start = useCallback(() => aiInsightsApi.generate(matchResultId), [matchResultId])
  const onSucceeded = useCallback(() => {
    queryClient.invalidateQueries({ queryKey: ['match-analysis', matchResultId, 'ai-insights'] })
  }, [queryClient, matchResultId])
  const generation = useBackgroundJob<void, AiInsightReport>(start, {
    onSucceeded,
    slot: `ai-insights:${matchResultId}`,
  })

  return { query, generation }
}

/** Metric trends of the match's players; pass enabled=false until there is a report to attach them to. */
export function useAiTrends(matchResultId: string, enabled: boolean) {
  return useQuery({
    queryKey: ['match-analysis', matchResultId, 'ai-trends'],
    queryFn: () => aiInsightsApi.trends(matchResultId),
    enabled,
    retry: false,
  })
}
