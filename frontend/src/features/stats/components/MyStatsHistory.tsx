import { AddDemoEmptyState } from './AddDemoEmptyState'
import { RATING_HINT } from '../../../constants'
import { useMyStatsHistory } from '../hooks/useStats'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

/** Table view of the current user's stats across every logged match, oldest first. */
export function MyStatsHistory() {
  const { data: history, isLoading, isError } = useMyStatsHistory()

  if (isLoading) {
    return <SectionLoading label="Ładowanie Twoich statystyk…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać statystyk." />
  }

  if (history?.length === 0) {
    return (
      <AddDemoEmptyState
        title="Nie masz jeszcze statystyk w żadnym meczu."
        description="Pojawią się po dodaniu demki do wyniku meczu."
      />
    )
  }

  const avgRating = history ? history.reduce((sum, entry) => sum + entry.rating, 0) / history.length : 0

  return (
    <div className="w-full">
      <h2 className="mb-1 font-medium">Twoje mecze</h2>
      <p className="mb-2 text-sm text-text-muted">
        Średnia ocena HarnasHub: <span className="font-medium text-text">{avgRating.toFixed(2)}</span> z{' '}
        {history?.length} {history?.length === 1 ? 'meczu' : 'meczów'}
      </p>

      <div className="overflow-x-auto rounded-xl border border-surface-border">
        <table className="w-full text-left text-sm">
          <thead className="text-text-subtle">
            <tr>
              <th className="p-2 font-normal">Data</th>
              <th className="p-2 font-normal">Rywal</th>
              <th className="p-2 font-normal">K</th>
              <th className="p-2 font-normal">D</th>
              <th className="p-2 font-normal">A</th>
              <th className="p-2 font-normal">ADR</th>
              <th className="p-2 font-normal">HS%</th>
              <th className="p-2 font-normal" title={RATING_HINT}>
                Ocena HarnasHub
              </th>
            </tr>
          </thead>
          <tbody>
            {history?.map((entry) => (
              <tr key={entry.matchResultId} className="border-t border-surface-border text-text-muted">
                <td className="p-2 whitespace-nowrap">{dateFormatter.format(new Date(entry.playedAtUtc))}</td>
                <td className="min-w-36 p-2">{entry.opponent}</td>
                <td className="p-2">{entry.kills}</td>
                <td className="p-2">{entry.deaths}</td>
                <td className="p-2">{entry.assists}</td>
                <td className="p-2">{entry.adr.toFixed(0)}</td>
                <td className="p-2">{entry.headshotPercentage.toFixed(0)}</td>
                <td className="p-2">{entry.rating.toFixed(2)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
