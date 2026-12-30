import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { MapSide } from '../../../services/mapStrategyApi'
import { replayApi, type BoardSource, type ReplaySource } from '../../../services/replayApi'

/** Fetches the 2D replay of one round of a match, an opponent demo or a pro demo (the last one seen from `side`). */
export function useRoundReplay(
  source: ReplaySource,
  sourceId: string,
  roundNumber: number,
  side: MapSide = 'T',
) {
  return useQuery({
    queryKey: ['round-replay', source, sourceId, roundNumber, source === 'ProDemo' ? side : null],
    queryFn: () => {
      if (source === 'Match') return replayApi.getMatchRound(sourceId, roundNumber)
      return source === 'OpponentDemo'
        ? replayApi.getOpponentDemoRound(sourceId, roundNumber)
        : replayApi.getProDemoRound(sourceId, roundNumber, side)
    },
  })
}

/** Saves the replayed round at a given second as a new analysis board. */
export function useCreateBoardFromRound(source: BoardSource, sourceId: string, roundNumber: number) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (second: number) => replayApi.createBoardFromRound({ source, sourceId, roundNumber, second }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['analysis-boards'] })
    },
  })
}
