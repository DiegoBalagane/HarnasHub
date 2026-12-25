import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { keyMomentsApi } from '../../../services/keyMomentsApi'

/** A match's key moments with sharing and taking back; both reload the moments, also after a refusal. */
export function useKeyMoments(matchResultId: string) {
  const queryClient = useQueryClient()
  const queryKey = ['match-analysis', matchResultId, 'key-moments']
  const reload = () => queryClient.invalidateQueries({ queryKey })

  const query = useQuery({ queryKey, queryFn: () => keyMomentsApi.get(matchResultId), retry: false })
  const approve = useMutation({
    mutationFn: ({ fingerprint, momentIds }: { fingerprint: string; momentIds: string[] }) =>
      keyMomentsApi.approve(matchResultId, fingerprint, momentIds),
    onSettled: reload,
  })
  const revoke = useMutation({ mutationFn: () => keyMomentsApi.revoke(matchResultId), onSettled: reload })

  return { query, approve, revoke }
}
