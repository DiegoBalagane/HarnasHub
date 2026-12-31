import { Link } from 'react-router-dom'
import { Card } from '../../../components/ui/Card'
import type { DashboardSummary } from '../../../services/dashboardApi'
import type { TeamTrendPoint } from '../../../services/statsApi'
import { scoreOutcomeLabel, scoreToneClass } from '../../results/scoreTone'
import { recordLabel } from '../../stats/trendLabels'
import { attendanceLabel } from '../today'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })
const rowClass = 'flex min-h-11 items-center justify-between gap-3'

/** Score of the latest logged match with its outcome in words. */
export function LastMatchCard({ match }: { match: NonNullable<DashboardSummary['lastMatch']> }) {
  return (
    <Card>
      <Link to={`/results/${match.matchResultId}`} className="flex flex-col gap-2">
        <span className="text-sm text-text-muted">Ostatni mecz</span>
        <span className="flex items-baseline justify-between gap-2">
          <span className="min-w-0 truncate font-semibold">vs {match.opponent}</span>
          <span
            className={`flex shrink-0 items-baseline gap-2 whitespace-nowrap ${scoreToneClass(match.ourScore, match.opponentScore)}`}
          >
            <span className="text-sm font-semibold">
              {scoreOutcomeLabel(match.ourScore, match.opponentScore)}
            </span>
            <span className="score text-2xl">
              {match.ourScore}:{match.opponentScore}
            </span>
          </span>
        </span>
        <span className="text-sm text-text-muted">
          {match.mapName ? `${match.mapName} · ` : ''}
          {dateFormatter.format(new Date(match.playedAtUtc))}
        </span>
      </Link>
    </Card>
  )
}

interface FormCardProps {
  summary: DashboardSummary
  latest: TeamTrendPoint | null
}

/** Team win rate, own rating and attendance; rows without data are left out. */
export function FormCard({ summary, latest }: FormCardProps) {
  const { myRecentPerformance: mine, attendance } = summary

  return (
    <Card>
      <h2 className="font-semibold">Forma</h2>
      {latest && (
        <Link to="/stats" className={rowClass}>
          <span className="text-sm text-text-muted">Skuteczność drużyny ({recordLabel(latest)})</span>
          <span className="shrink-0 font-semibold">{latest.winRatePercentage.toFixed(0)}%</span>
        </Link>
      )}
      {mine && (
        <Link to="/stats" className={rowClass}>
          <span className="text-sm text-text-muted">
            {mine.matchesCounted === 1
              ? 'Twoja ocena HarnasHub z ostatniego meczu'
              : `Twoja ocena HarnasHub z ostatnich ${mine.matchesCounted} meczów`}
          </span>
          <span className="shrink-0 font-semibold">{mine.avgRating.toFixed(2)}</span>
        </Link>
      )}
      <Link to="/attendance" className={`${rowClass} text-sm text-text-muted`}>
        {attendanceLabel(attendance.lateCount, attendance.absentCount)}
      </Link>
    </Card>
  )
}
