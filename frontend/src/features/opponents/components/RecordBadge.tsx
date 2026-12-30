import { memo } from 'react'

interface RecordBadgeProps {
  wins: number
  losses: number
  draws: number
}

/** Head-to-head record ("Wygrane 3 · Przegrane 1", draws only when there were any), or a note when the team hasn't
 * played them yet. */
export const RecordBadge = memo(function RecordBadge({ wins, losses, draws }: RecordBadgeProps) {
  if (wins + losses + draws === 0) {
    return <span className="shrink-0 text-sm whitespace-nowrap text-text-subtle">brak meczów</span>
  }

  return (
    <span className="shrink-0 text-sm whitespace-nowrap tabular-nums">
      <span className="text-success-400">Wygrane {wins}</span>
      <span className="text-text-subtle"> · </span>
      <span className="text-danger-400">Przegrane {losses}</span>
      {draws > 0 && (
        <>
          <span className="text-text-subtle"> · </span>
          <span className="text-text-muted">Remisy {draws}</span>
        </>
      )}
    </span>
  )
})
