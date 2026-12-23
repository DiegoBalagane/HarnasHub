import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'

export type AiInsightStatus =
  'Ready' | 'NotGenerated' | 'NotConfigured' | 'CostLimitExceeded' | 'Failed' | 'TeamUnknown'

/** One cited metric, id as `Name:Side` or `Name:Side:Variant`, with the numbers the server computed. */
export interface AiEvidence {
  id: string
  numerator: number
  sample: number
}

/** One model-written finding about one of our players. */
export interface AiFinding {
  steamId64: string
  playerName: string
  type: 'improve' | 'keep'
  text: string
  metrics: AiEvidence[]
  rounds: number[]
  confidence: 'low' | 'medium' | 'high'
  /** Insight code under which the finding is rated. */
  key: string
}

/** One of our players who played in the match. */
export interface AiPlayer {
  steamId64: string
  playerName: string
}

/** One metric in the recent matches against the ones before. */
export interface MetricTrend {
  id: string
  recentNumerator: number
  recentSample: number
  previousNumerator: number
  previousSample: number
  direction: 'Better' | 'Worse' | 'Unclear'
}

/** One player's trend; metrics only where both windows have enough samples. */
export interface PlayerTrend {
  steamId64: string
  recentMatches: number
  previousMatches: number
  metrics: MetricTrend[]
}

/** Model-written findings of one match; any status but Ready means there are none. */
export interface AiInsightReport {
  status: AiInsightStatus
  generatedAtUtc: string | null
  rejectedCount: number
  findings: AiFinding[]
  /** Our players of the match, also those without findings or without a report. */
  players: AiPlayer[]
}

export const aiInsightsApi = {
  get: (matchResultId: string) => apiClient.get<AiInsightReport>(API_ENDPOINTS.aiInsights(matchResultId)),
  trends: (matchResultId: string) =>
    apiClient.get<{ players: PlayerTrend[] }>(API_ENDPOINTS.aiTrends(matchResultId)),
  /** Starts a background job (result: AiInsightReport). */
  generate: (matchResultId: string) =>
    apiClient.post<JobAccepted>(API_ENDPOINTS.aiInsights(matchResultId), {}),
}
