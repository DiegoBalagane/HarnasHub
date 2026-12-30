import type { TeamTrendPoint } from '../../services/statsApi'

/** "wygrane 1, remisy 1, przegrane 1" record of a trend point; the draws part only shows when there were any. */
export function recordLabel(
  point: Pick<TeamTrendPoint, 'cumulativeWins' | 'cumulativeLosses' | 'cumulativeDraws'>,
): string {
  const draws = point.cumulativeDraws ?? 0
  return draws > 0
    ? `wygrane ${point.cumulativeWins}, remisy ${draws}, przegrane ${point.cumulativeLosses}`
    : `wygrane ${point.cumulativeWins}, przegrane ${point.cumulativeLosses}`
}
