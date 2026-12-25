import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'
import { opponentDemoInsightsApi, type OpponentAiSummary } from '../../../services/opponentDemoInsightsApi'
import { useBackgroundJob } from '../../jobs/hooks/useBackgroundJob'

/** Root query key of the AI summaries of every opponent. */
export const AI_SUMMARY_KEY = 'opponent-ai-summary'

/** Query key of one opponent's AI summary. */
export function aiSummaryKey(name: string) {
  return [AI_SUMMARY_KEY, name.trim().toLowerCase()]
}

/** The stored AI summary of an opponent plus the background job that generates it (Coach/Manager). */
export function useOpponentAiSummary(name: string) {
  const queryClient = useQueryClient()
  const key = name.trim().toLowerCase()
  const query = useQuery({
    queryKey: aiSummaryKey(name),
    queryFn: () => opponentDemoInsightsApi.getAiSummary(name),
    enabled: key !== '',
    retry: false,
  })

  const start = useCallback(() => opponentDemoInsightsApi.generateAiSummary(name), [name])
  const onSucceeded = useCallback(() => {
    queryClient.invalidateQueries({ queryKey: aiSummaryKey(key) })
  }, [queryClient, key])
  const generation = useBackgroundJob<void, OpponentAiSummary>(start, {
    onSucceeded,
    slot: `opponent-ai-summary:${key}`,
  })

  return { query, generation }
}
