import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { roundCommentsApi } from '../../../services/roundCommentsApi'

const commentsKey = (matchResultId: string) => ['round-comments', matchResultId]

/** All round comments of one match. */
export function useRoundComments(matchResultId: string) {
  return useQuery({
    queryKey: commentsKey(matchResultId),
    queryFn: () => roundCommentsApi.getComments(matchResultId),
  })
}

/** Adds a comment to a round. */
export function useAddRoundComment(matchResultId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (comment: { roundNumber: number; text: string; taggedUserId: string | null }) =>
      roundCommentsApi.addComment(matchResultId, comment),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: commentsKey(matchResultId) }),
  })
}

/** Removes a comment (its author or the staff). */
export function useDeleteRoundComment(matchResultId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (commentId: string) => roundCommentsApi.deleteComment(matchResultId, commentId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: commentsKey(matchResultId) }),
  })
}
