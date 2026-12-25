import { memo } from 'react'
import type { ActiveLineup } from '../../../services/opponentReportApi'
import { inactiveSummary, inactiveTitle, lineupHeading, lineupPlayerLabel } from '../lineup'

/** Report header line: the lineup the numbers are based on (current ESEA season when known), why, and the other team members collapsed below. */
export const ActiveLineupSection = memo(function ActiveLineupSection({ lineup }: { lineup: ActiveLineup }) {
  if (lineup.active.length === 0 && lineup.inactive.length === 0) {
    return null
  }

  return (
    <div className="flex flex-col gap-1 text-sm text-text-muted">
      <p>
        <span className="text-text-muted">{lineupHeading(lineup)}:</span>{' '}
        {lineup.active.map((player) => lineupPlayerLabel(player, lineup.windowGames)).join(', ') || '—'}
      </p>
      <p className="text-xs text-text-subtle">
        {lineup.seasonCompetition ? `${lineup.seasonCompetition} · ` : ''}
        {lineup.basis}
      </p>
      {lineup.inactive.length > 0 && (
        <details className="text-xs">
          <summary className="flex min-h-11 cursor-pointer items-center select-none text-text-muted hover:text-text">
            {inactiveSummary(lineup)}
          </summary>
          <ul className="mt-1 flex flex-wrap gap-2">
            {lineup.inactive.map((player) => (
              <li
                key={player.playerId}
                title={inactiveTitle(player, lineup)}
                className="rounded-full border border-surface-border px-2 py-0.5 text-text-subtle"
              >
                {player.nickname}
              </li>
            ))}
          </ul>
        </details>
      )}
    </div>
  )
})
