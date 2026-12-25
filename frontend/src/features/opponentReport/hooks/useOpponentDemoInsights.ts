import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { opponentDemoInsightsApi } from '../../../services/opponentDemoInsightsApi'

/** Root query key of the demo insights of every opponent. */
export const DEMO_INSIGHTS_KEY = 'opponent-demo-insights'

/** Query key of one opponent's demo insights. */
export function demoInsightsKey(name: string) {
  return [DEMO_INSIGHTS_KEY, name.trim().toLowerCase()]
}

/** What the opponent's demos tell (findings, maps, players, sources). */
export function useOpponentDemoInsights(name: string) {
  return useQuery({
    queryKey: demoInsightsKey(name),
    queryFn: () => opponentDemoInsightsApi.getInsights(name),
    enabled: name.trim() !== '',
  })
}

/** Looks the demo players up on FACEIT; found accounts are saved, so the insights are refetched. */
export function useFindOpponentOnFaceit(name: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => opponentDemoInsightsApi.findOnFaceit(name),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: demoInsightsKey(name) }),
  })
}
