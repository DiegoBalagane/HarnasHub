import { memo } from 'react'

interface RecordBadgeProps {
  wins: number
  losses: number
  draws: number
}

/** Compact head-to-head record ("3W · 1P · 0R"), or a dash when the team hasn't played them yet. */
export const RecordBadge = memo(function RecordBadge({ wins, losses, draws }: RecordBadgeProps) {
  if (wins + losses + draws === 0) {
    return <span className="shrink-0 text-sm whitespace-nowrap text-text-subtle">brak meczów</span>
  }

  return (
    <span className="shrink-0 text-sm whitespace-nowrap tabular-nums">
      <span className="text-success-400">{wins}W</span>
      <span className="text-text-subtle"> · </span>
      <span className="text-danger-400">{losses}P</span>
      <span className="text-text-subtle"> · </span>
      <span className="text-text-muted">{draws}R</span>
    </span>
  )
})
