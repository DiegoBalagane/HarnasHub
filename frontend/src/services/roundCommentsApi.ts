import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

/** One comment on a round of our match. */
export interface RoundComment {
  id: string
  roundNumber: number
  text: string
  authorName: string
  taggedUserId: string | null
  taggedName: string | null
  createdAtUtc: string
  canDelete: boolean
}

export const roundCommentsApi = {
  getComments: (matchResultId: string) =>
    apiClient.get<RoundComment[]>(API_ENDPOINTS.roundComments(matchResultId)),
  addComment: (
    matchResultId: string,
    comment: { roundNumber: number; text: string; taggedUserId: string | null },
  ) => apiClient.post<void>(API_ENDPOINTS.roundComments(matchResultId), comment),
  deleteComment: (matchResultId: string, commentId: string) =>
    apiClient.delete<void>(`${API_ENDPOINTS.roundComments(matchResultId)}/${commentId}`),
}
