import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type GoalMetric = 'Rating' | 'Kast' | 'Adr' | 'Headshot'

/** A development goal with the watched numbers of the latest matches, oldest first. */
export interface PlayerGoal {
  id: string
  userId: string
  metric: GoalMetric
  target: number
  matches: number
  metCount: number
  values: number[]
}

export interface SetGoalPayload {
  userId: string | null
  metric: GoalMetric
  target: number
  matches: number
}

export const goalsApi = {
  getGoals: (userId: string | null) => apiClient.get<PlayerGoal[]>(API_ENDPOINTS.goals.list(userId)),
  setGoal: (payload: SetGoalPayload) => apiClient.put<void>(API_ENDPOINTS.goals.list(null), payload),
  deleteGoal: (goalId: string) => apiClient.delete<void>(API_ENDPOINTS.goals.byId(goalId)),
}
