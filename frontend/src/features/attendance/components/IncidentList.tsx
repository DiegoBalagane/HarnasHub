import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { parseIsoDate } from '../../availability/weekDates'
import { useAttendanceIncidents, useDeleteIncident } from '../hooks/useAttendance'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

const typeLabels: Record<string, string> = {
  Late: 'Spóźnienie',
  Absent: 'Nieobecność',
}

/** Flat feed of every logged incident, newest first — visible to everyone, removable by Coach/Manager. */
export function IncidentList() {
  const { data: incidents, isLoading, isError } = useAttendanceIncidents()
  const deleteIncident = useDeleteIncident()
  const canManage = useIsCoachOrManager()

  if (isLoading) {
    return <SectionLoading label="Ładowanie…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać wpisów." />
  }

  if (incidents?.length === 0) {
    return <p className="text-text-muted">Brak wpisów.</p>
  }

  return (
    <ul className="flex flex-col gap-2">
      {incidents?.map((incident) => (
        <li
          key={incident.id}
          className="flex items-center justify-between gap-3 rounded-md border border-surface-border px-3 py-2 text-sm"
        >
          <div>
            <span className="font-medium">{incident.playerName}</span>{' '}
            <span className={incident.type === 'Absent' ? 'text-danger-400' : 'text-warning-400'}>
              {typeLabels[incident.type]}
            </span>{' '}
            <span className="text-text-subtle">
              · {dateFormatter.format(parseIsoDate(incident.occurredOn))}
            </span>
            {incident.note && <p className="text-xs text-text-subtle">{incident.note}</p>}
          </div>

          {canManage && (
            <button
              type="button"
              onClick={() => deleteIncident.mutate(incident.id)}
              disabled={deleteIncident.isPending}
              className="min-w-11 text-xs text-text-subtle transition hover:text-danger-400 disabled:opacity-50"
            >
              Usuń
            </button>
          )}
        </li>
      ))}
    </ul>
  )
}
