import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

/** One metric in the recent matches against the ones before, id as `Name:Side` or `Name:Side:Variant`. */
export interface MetricTrend {
  id: string
  recentNumerator: number
  recentSample: number
  previousNumerator: number
  previousSample: number
  direction: 'Better' | 'Worse' | 'Unclear'
}

/** One of our players of the match with their trend; metrics only where both windows have enough samples. */
export interface PlayerTrend {
  steamId64: string
  playerName: string
  recentMatches: number
  previousMatches: number
  metrics: MetricTrend[]
}

export const playerTrendsApi = {
  get: (matchResultId: string) =>
    apiClient.get<{ players: PlayerTrend[] }>(API_ENDPOINTS.playerTrends(matchResultId)),
}
