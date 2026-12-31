import { memo } from 'react'
import { RATING_HINT } from '../../../constants'
import type { PlayerMatchStat } from '../../../services/statsApi'
import { ExcludePlayerButton } from '../../match-analysis/components/ExcludePlayerButton'

const columns: readonly { label: string; title?: string; value: (stat: PlayerMatchStat) => string }[] = [
  { label: 'K', title: 'Zabójstwa', value: (s) => String(s.kills) },
  { label: 'D', title: 'Śmierci', value: (s) => String(s.deaths) },
  { label: 'A', title: 'Asysty', value: (s) => String(s.assists) },
  { label: 'ADR', title: 'Średnie obrażenia na rundę', value: (s) => s.adr.toFixed(0) },
  { label: 'HS%', title: 'Procent zabójstw w głowę', value: (s) => s.headshotPercentage.toFixed(0) },
  {
    label: 'Ocena HarnasHub',
    title: RATING_HINT,
    value: (s) => s.rating.toFixed(2),
  },
  {
    label: 'Entry K/D',
    title: 'Pierwsze zabójstwa rundy i pierwsze zgony',
    value: (s) => (s.entryKills !== null ? `${s.entryKills}/${s.entryDeaths}` : '—'),
  },
  {
    label: 'KAST%',
    title: 'Procent rund z killem, asystą, przeżyciem lub trade’em',
    value: (s) => (s.kastPercentage !== null ? `${s.kastPercentage.toFixed(0)}%` : '—'),
  },
  {
    label: 'Multi',
    title: 'Rundy z 2/3/4/5 killami',
    value: (s) =>
      s.multiKill2K !== null ? `${s.multiKill2K}/${s.multiKill3K}/${s.multiKill4K}/${s.multiKill5K}` : '—',
  },
  {
    label: 'UtilDmg',
    title: 'Obrażenia od granatów i ognia',
    value: (s) => String(s.utilityDamage ?? '—'),
  },
  { label: 'FlashA', title: 'Asysty za oślepienie', value: (s) => String(s.flashAssists ?? '—') },
]

interface MatchStatsTableProps {
  matchResultId: string
  stats: readonly PlayerMatchStat[]
  selectedPlayer?: string
}

/** Per-player stat table; on a phone it scrolls inside its card with the nickname pinned. */
export const MatchStatsTable = memo(function MatchStatsTable({
  matchResultId,
  stats,
  selectedPlayer,
}: MatchStatsTableProps) {
  return (
    <div className="min-w-0 overflow-x-auto rounded-xl bg-surface-card">
      <table className="w-full text-left text-sm whitespace-nowrap [&_td]:px-1.5 [&_th]:px-1.5">
        <thead className="text-xs text-text-subtle">
          <tr>
            <th className="sticky left-0 bg-surface-card py-2 font-normal">Gracz</th>
            {columns.map((column) => (
              <th
                key={column.label}
                className={`py-2 font-normal ${column.title === RATING_HINT ? 'whitespace-normal' : ''}`}
                title={column.title}
              >
                {column.label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="tabular-nums">
          {stats.map((stat) => (
            <tr
              key={stat.id}
              aria-current={selectedPlayer === stat.id || undefined}
              className={`border-t border-surface-border ${selectedPlayer === stat.id ? 'bg-surface-raised' : ''}`}
            >
              <td className="sticky left-0 bg-surface-card py-1">
                <span
                  className="inline-block max-w-28 truncate align-middle sm:max-w-56"
                  title={stat.displayName}
                >
                  {stat.displayName}
                </span>
                {stat.steamId64 && (
                  <ExcludePlayerButton
                    matchResultId={matchResultId}
                    steamId64={stat.steamId64}
                    name={stat.displayName}
                  />
                )}
              </td>
              {columns.map((column) => (
                <td key={column.label} className="py-1 text-text-muted">
                  {column.value(stat)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
})
