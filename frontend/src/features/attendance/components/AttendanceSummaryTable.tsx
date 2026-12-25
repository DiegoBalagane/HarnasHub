import { useAttendanceSummary } from '../hooks/useAttendance'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

/** Team-wide overview: every roster player's total lateness/absence counts — visible to everyone. */
export function AttendanceSummaryTable() {
  const { data: entries, isLoading, isError } = useAttendanceSummary()

  if (isLoading) {
    return <SectionLoading label="Ładowanie…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać podsumowania." />
  }

  if (entries?.length === 0) {
    return <p className="text-text-muted">Brak zawodników do pokazania.</p>
  }

  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead className="text-text-subtle">
          <tr>
            <th className="pb-2 pr-3 font-normal">Zawodnik</th>
            <th className="pb-2 pr-3 font-normal">Spóźnienia</th>
            <th className="pb-2 pr-3 font-normal">Nieobecności</th>
          </tr>
        </thead>
        <tbody>
          {entries?.map((entry) => (
            <tr key={entry.userId} className="border-t border-surface-card text-text-muted">
              <td className="py-1.5 pr-3 font-medium">{entry.playerName}</td>
              <td className="pr-3">{entry.lateCount}</td>
              <td className="pr-3">{entry.absentCount}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
