import { useQuery } from '@tanstack/react-query'
import { matchAnalysisApi } from '../../../services/matchAnalysisApi'

/** Which pro demos a map is compared with; also for players, who do not see the match summary. */
export function useProStatus(mapName: string | null | undefined) {
  return useQuery({
    queryKey: ['pro-status', mapName ?? null],
    queryFn: () => matchAnalysisApi.getProStatus(mapName),
  })
}
