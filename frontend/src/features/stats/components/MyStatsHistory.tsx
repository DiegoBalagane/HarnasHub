import { Link } from 'react-router-dom'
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
      <p className="text-text-muted">
        Nie masz jeszcze statystyk w żadnym meczu — pojawią się po zaimportowaniu demki w{' '}
        <Link to="/results" className="text-primary-400 hover:underline">
          Wynikach
        </Link>
        .
      </p>
    )
  }

  const avgRating = history ? history.reduce((sum, entry) => sum + entry.rating, 0) / history.length : 0

  return (
    <div className="w-full">
      <p className="mb-2 text-sm text-text-muted">
        Średni rating: <span className="font-medium text-text">{avgRating.toFixed(2)}</span> z{' '}
        {history?.length} meczów
      </p>

      <div className="overflow-x-auto rounded-md border border-surface-border">
        <table className="w-full text-left text-sm">
          <thead className="text-text-subtle">
            <tr>
              <th className="p-2 font-normal">Data</th>
              <th className="p-2 font-normal">Przeciwnik</th>
              <th className="p-2 font-normal">K</th>
              <th className="p-2 font-normal">D</th>
              <th className="p-2 font-normal">A</th>
              <th className="p-2 font-normal">ADR</th>
              <th className="p-2 font-normal">HS%</th>
              <th className="p-2 font-normal">Rating</th>
            </tr>
          </thead>
          <tbody>
            {history?.map((entry) => (
              <tr key={entry.matchResultId} className="border-t border-surface-border text-text-muted">
                <td className="p-2">{dateFormatter.format(new Date(entry.playedAtUtc))}</td>
                <td className="p-2">{entry.opponent}</td>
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
