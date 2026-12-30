import { ClampedText } from '../../../components/ClampedText'
import { Badge } from '../../../components/ui/Badge'
import { Card, ListRow } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Menu } from '../../../components/ui/Menu'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { attendanceApi } from '../../../services/attendanceApi'
import { useDeferredDelete, useHiddenIds } from '../../../services/deferredDelete'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { parseIsoDate } from '../../availability/weekDates'
import { useAttendanceIncidents } from '../hooks/useAttendance'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

const typeLabels = { Late: 'Spóźnienie', Absent: 'Nieobecność' }

/** Every logged incident, newest first; Coach/Manager can remove one, with a few seconds to undo. */
export function IncidentList() {
  const { data: incidents, isPending, isError } = useAttendanceIncidents()
  const canManage = useIsCoachOrManager()
  const hidden = useHiddenIds((state) => state.ids)
  const remove = useDeferredDelete({
    remove: (id) => attendanceApi.deleteIncident(id),
    invalidate: [['attendance'], ['dashboard']],
    errorMessage: 'Nie udało się usunąć wpisu.',
  })

  if (isPending) return <SectionLoading label="Ładowanie…" />
  if (isError) return <SectionError message="Nie udało się pobrać wpisów." />

  const visible = incidents.filter((incident) => !hidden.has(incident.id))
  if (visible.length === 0) {
    return (
      <EmptyState
        title="Brak wpisów."
        description={
          canManage
            ? 'Dodaj spóźnienie lub nieobecność przyciskiem „+ Dodaj wpis”.'
            : 'Trener lub manager dodaje tu spóźnienia i nieobecności.'
        }
      />
    )
  }

  return (
    <Card>
      <ul>
        {visible.map((incident) => {
          const date = dateFormatter.format(parseIsoDate(incident.occurredOn))
          return (
            <li key={incident.id}>
              <ListRow
                title={incident.playerName}
                description={
                  <span className="flex flex-col items-start gap-1 whitespace-normal">
                    <Badge tone={incident.type === 'Absent' ? 'danger' : 'warning'}>
                      {typeLabels[incident.type]}
                    </Badge>
                    <ClampedText text={incident.note ? `${date} · ${incident.note}` : date} />
                  </span>
                }
                actions={
                  canManage && (
                    <Menu
                      label={`Więcej: ${incident.playerName}, ${date}`}
                      items={[
                        {
                          label: 'Usuń',
                          icon: 'trash',
                          danger: true,
                          onSelect: () => remove(incident.id, 'Usunięto wpis.'),
                        },
                      ]}
                    />
                  )
                }
              />
            </li>
          )
        })}
      </ul>
    </Card>
  )
}
