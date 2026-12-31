import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

/** Players only ever get 'Hidden' or 'Ready'; the rest explain to a coach why there is nothing. */
export type KeyMomentsStatus = 'Hidden' | 'Ready' | 'TeamUnknown' | 'NoPositions' | 'NoUsableRounds'

/** One moment of a round, described by the server. */
export interface KeyMoment {
  id: string
  roundNumber: number
  kind: 'Loss' | 'Gain'
  title: string
  detail: string
}

/** The moments and summaries the caller may see. */
export interface KeyMomentsContent {
  moments: KeyMoment[]
  winnableRounds: number[]
  untradedSummary: string | null
}

/** The approval state, sent to a coach or manager only. */
export interface KeyMomentsReview {
  fingerprint: string
  approved: boolean
  outdated: boolean
  approvedAtUtc: string | null
  approvedByName: string | null
  hiddenMomentIds: string[]
  testedOnOwnMatches: boolean
  /** The model does worse on our matches than a plain table. */
  ownMatchesWarning?: boolean
}

/** The answer of the key moments read. */
export interface KeyMoments {
  status: KeyMomentsStatus
  content: KeyMomentsContent | null
  review: KeyMomentsReview | null
}

/** Key moments of a match and their sharing with the team. */
export const keyMomentsApi = {
  get: (matchResultId: string) => apiClient.get<KeyMoments>(API_ENDPOINTS.keyMoments(matchResultId)),
  approve: (matchResultId: string, fingerprint: string, momentIds: string[]) =>
    apiClient.put<void>(API_ENDPOINTS.keyMomentsApproval(matchResultId), { fingerprint, momentIds }),
  revoke: (matchResultId: string) => apiClient.delete<void>(API_ENDPOINTS.keyMomentsApproval(matchResultId)),
}
