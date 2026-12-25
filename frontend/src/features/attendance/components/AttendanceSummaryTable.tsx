import { Badge } from '../../../components/ui/Badge'
import { Card, ListRow } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useAttendanceSummary } from '../hooks/useAttendance'

/** Every roster player's late and absent counts, visible to everyone. */
export function AttendanceSummaryTable() {
  const { data: entries, isPending, isError } = useAttendanceSummary()

  if (isPending) return <SectionLoading label="Ładowanie…" />
  if (isError) return <SectionError message="Nie udało się pobrać podsumowania." />
  if (entries.length === 0) return <p className="text-text-muted">Brak zawodników do pokazania.</p>

  return (
    <Card>
      <ul>
        {entries.map((entry) => (
          <li key={entry.userId}>
            <ListRow
              title={entry.playerName}
              // Under the name, so the counts never squeeze it on a narrow phone.
              description={
                entry.lateCount === 0 && entry.absentCount === 0 ? (
                  <span className="flex">
                    <Badge tone="success" icon="check">
                      Bez wpisów
                    </Badge>
                  </span>
                ) : (
                  <span className="flex flex-wrap gap-1">
                    <Badge tone="warning">Spóźnienia: {entry.lateCount}</Badge>
                    <Badge tone="danger">Nieobecności: {entry.absentCount}</Badge>
                  </span>
                )
              }
            />
          </li>
        ))}
      </ul>
    </Card>
  )
}
