import { useState } from 'react'
import { DatePicker } from '../../../components/ui/DateTimePicker'
import { useRoster } from '../../roster/hooks/useRoster'
import type { AttendanceIncidentType } from '../../../services/attendanceApi'
import { useAddIncident } from '../hooks/useAttendance'

const todayIso = () => new Date().toISOString().slice(0, 10)

interface AddIncidentFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
}

/** Coach/Manager-only form to log a lateness or absence for a roster player on a training day. */
export function AddIncidentForm({ onDone }: AddIncidentFormProps) {
  const { data: roster } = useRoster()
  const addIncident = useAddIncident()

  const [userId, setUserId] = useState('')
  const [type, setType] = useState<AttendanceIncidentType>('Late')
  const [occurredOn, setOccurredOn] = useState(todayIso())
  const [note, setNote] = useState('')

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    addIncident.mutate(
      { userId, type, occurredOn, note: note.trim() === '' ? null : note.trim() },
      {
        onSuccess: () => {
          setUserId('')
          setNote('')
          onDone?.()
        },
      },
    )
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="flex flex-wrap items-end gap-2 rounded-md border border-surface-border p-3"
    >
      <label className="flex flex-col gap-1 text-xs text-text-muted">
        Zawodnik
        <select
          required
          value={userId}
          onChange={(event) => setUserId(event.target.value)}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm text-text outline-none focus:border-control-border"
        >
          <option value="" disabled>
            Wybierz…
          </option>
          {roster?.map((member) => (
            <option key={member.id} value={member.id}>
              {member.inGameNickname ?? member.displayName}
            </option>
          ))}
        </select>
      </label>

      <label className="flex flex-col gap-1 text-xs text-text-muted">
        Rodzaj
        <select
          value={type}
          onChange={(event) => setType(event.target.value as AttendanceIncidentType)}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm text-text outline-none focus:border-control-border"
        >
          <option value="Late">Spóźnienie</option>
          <option value="Absent">Nieobecność</option>
        </select>
      </label>

      <label className="flex flex-col gap-1 text-xs text-text-muted">
        Data
        <DatePicker label="Data" value={occurredOn} onChange={setOccurredOn} />
      </label>

      <label className="flex flex-1 min-w-[10rem] flex-col gap-1 text-xs text-text-muted">
        Notatka (opcjonalnie)
        <input
          value={note}
          onChange={(event) => setNote(event.target.value)}
          maxLength={300}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm text-text outline-none focus:border-control-border"
        />
      </label>

      <button
        type="submit"
        disabled={addIncident.isPending || userId === ''}
        className="rounded-md bg-primary-500 px-4 py-2 text-sm font-medium text-primary-950 transition hover:bg-primary-400 disabled:opacity-50"
      >
        {addIncident.isPending ? 'Zapisywanie…' : 'Dodaj'}
      </button>

      {addIncident.isError && <p className="w-full text-sm text-danger-400">Nie udało się zapisać wpisu.</p>}
    </form>
  )
}
