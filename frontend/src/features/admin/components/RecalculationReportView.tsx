import { Card } from '../../../components/ui/Card'
import type { RecalculatedStat, RecalculationReport } from '../../../services/adminApi'

const format = (value: number | null) =>
  value === null ? '—' : value.toLocaleString('pl-PL', { maximumFractionDigits: 2 })

/** Only the numbers that differ, as "KAST 60 → 70". */
function differences(change: RecalculatedStat): string {
  const pairs: [string, number | null, number][] = [
    ['K', change.oldKills, change.newKills],
    ['D', change.oldDeaths, change.newDeaths],
    ['A', change.oldAssists, change.newAssists],
    ['pierwsze zabójstwa', change.oldEntryKills, change.newEntryKills],
    ['pierwsze śmierci', change.oldEntryDeaths, change.newEntryDeaths],
    ['KAST', change.oldKast, change.newKast],
    ['Ocena HarnasHub', change.oldRating, change.newRating],
  ]
  return pairs
    .filter(([, before, after]) => format(before) !== format(after))
    .map(([label, before, after]) => `${label} ${format(before)} → ${format(after)}`)
    .join(' · ')
}

/** Lists, match by match, what a recalculation changes and what it leaves alone. */
export function RecalculationReportView({ report }: { report: RecalculationReport }) {
  return (
    <ul className="flex flex-col gap-3">
      {report.matches.map((match) => {
        const changes = report.changes.filter((c) => c.matchResultId === match.matchResultId)
        const skipped = report.skipped.filter((s) => s.matchResultId === match.matchResultId)
        return (
          <li key={match.matchResultId}>
            <Card className="flex flex-col gap-2 text-sm">
              <h3 className="font-medium break-words text-text">
                {match.opponent} · {new Date(match.playedAtUtc).toLocaleDateString('pl-PL')}
              </h3>
              {changes.length > 0 && (
                <ul aria-label="Zmiany" className="flex flex-col gap-1">
                  {changes.map((change) => (
                    <li key={change.statId} className="break-words text-text-muted">
                      <span className="text-text">{change.playerName}</span>: {differences(change)}
                    </li>
                  ))}
                </ul>
              )}
              {skipped.length > 0 && (
                <ul aria-label="Pominięte" className="flex flex-col gap-1">
                  {skipped.map((row, index) => (
                    <li key={row.statId ?? index} className="break-words text-warning-400">
                      Pominięto {row.playerName ?? 'cały mecz'}: {row.reason}
                    </li>
                  ))}
                </ul>
              )}
            </Card>
          </li>
        )
      })}
    </ul>
  )
}
