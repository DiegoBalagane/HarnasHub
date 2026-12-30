import type { GoalMetric } from '../../services/goalsApi'

export const goalMetricLabels: Record<GoalMetric, string> = {
  Rating: 'Ocena HarnasHub',
  Kast: 'KAST %',
  Adr: 'ADR',
  Headshot: 'HS %',
}

/** A watched number the way the ranking prints it. */
export function formatGoalValue(metric: GoalMetric, value: number): string {
  return metric === 'Rating' ? value.toFixed(2) : value.toFixed(0)
}
