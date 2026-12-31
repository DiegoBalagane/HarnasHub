import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { DatePicker } from '../../../components/ui/DateTimePicker'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { toIsoDate } from '../../availability/weekDates'
import { useRoster } from '../../roster/hooks/useRoster'
import type { AttendanceIncidentType } from '../../../services/attendanceApi'
import { useAddIncident } from '../hooks/useAttendance'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

const todayIso = () => toIsoDate(new Date())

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
  useUnsavedWork(userId !== '' || note !== '' || type !== 'Late' || occurredOn !== todayIso())

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    addIncident.mutate(
      { userId, type, occurredOn, note: note.trim() === '' ? null : note.trim() },
      {
        onSuccess: () => {
          setUserId('')
          setNote('')
          setType('Late')
          setOccurredOn(todayIso())
          onDone?.()
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <Field label="Zawodnik">
        {(control) => (
          <Select {...control} required value={userId} onChange={(event) => setUserId(event.target.value)}>
            <option value="" disabled>
              Wybierz…
            </option>
            {roster
              ?.filter((member) => member.role !== 'Guest' && !member.isCoach)
              .map((member) => (
                <option key={member.id} value={member.id}>
                  {member.inGameNickname ?? member.displayName}
                </option>
              ))}
          </Select>
        )}
      </Field>

      <Field label="Rodzaj">
        {(control) => (
          <Select
            {...control}
            value={type}
            onChange={(event) => setType(event.target.value as AttendanceIncidentType)}
          >
            <option value="Late">Spóźnienie</option>
            <option value="Absent">Nieobecność</option>
          </Select>
        )}
      </Field>

      <div className="flex flex-col gap-1">
        <span aria-hidden className="text-sm font-medium">
          Data
        </span>
        <DatePicker label="Data" value={occurredOn} onChange={setOccurredOn} />
      </div>

      <Field label="Notatka (opcjonalnie)">
        {(control) => (
          <Input
            {...control}
            value={note}
            onChange={(event) => setNote(event.target.value)}
            maxLength={300}
          />
        )}
      </Field>

      {addIncident.isError && <p className="text-sm text-danger-400">Nie udało się zapisać wpisu.</p>}

      <Button type="submit" isLoading={addIncident.isPending} disabled={userId === ''}>
        Dodaj
      </Button>
    </form>
  )
}
