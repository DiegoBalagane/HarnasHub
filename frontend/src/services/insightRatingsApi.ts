import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type InsightVerdict = 'Accurate' | 'Inaccurate' | 'Irrelevant'

/** One piece of coach feedback; insightCode is null for a finding the rules missed. */
export interface InsightRating {
  id: string
  insightCode: string | null
  verdict: InsightVerdict | null
  importance: number | null
  comment: string | null
  isMine: boolean
  /** A finding the players can read. */
  isShared?: boolean
}

/** A coach finding shared with the players. */
export interface CoachNote {
  id: string
  text: string
  importance: number | null
}

/** Verdict sent for one insight. */
export interface RateInsightInput {
  insightCode: string
  verdict: InsightVerdict
  importance: number | null
  comment: string | null
}

export const insightRatingsApi = {
  get: (matchResultId: string) => apiClient.get<InsightRating[]>(API_ENDPOINTS.insightRatings(matchResultId)),
  rate: (matchResultId: string, { insightCode, ...body }: RateInsightInput) =>
    apiClient.put<InsightRating>(API_ENDPOINTS.insightRating(matchResultId, insightCode), body),
  addMissed: (matchResultId: string, text: string, importance: number | null) =>
    apiClient.post<InsightRating>(API_ENDPOINTS.missedInsights(matchResultId), { text, importance }),
  remove: (matchResultId: string, ratingId: string) =>
    apiClient.delete<void>(API_ENDPOINTS.insightRating(matchResultId, ratingId)),
  setShared: (matchResultId: string, ratingId: string, shared: boolean) =>
    apiClient.put<void>(API_ENDPOINTS.insightSharing(matchResultId, ratingId), { shared }),
  getCoachNotes: (matchResultId: string) =>
    apiClient.get<CoachNote[]>(API_ENDPOINTS.coachNotes(matchResultId)),
  /** The anonymised test set of every rated match. */
  exportAll: () => apiClient.get<unknown>(API_ENDPOINTS.exportInsightRatings),
}
