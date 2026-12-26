import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { DatePicker } from '../../../components/ui/DateTimePicker'
import { Input } from '../../../components/ui/Input'
import { useUpdateVacation } from '../hooks/useAvailability'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface VacationEditRowProps {
  vacation: { id: string; startDate: string; endDate: string; reason: string | null }
  onDone: () => void
}

/** Inline form replacing one vacation row while it's being edited. */
export function VacationEditRow({ vacation, onDone }: VacationEditRowProps) {
  const [startDate, setStartDate] = useState(vacation.startDate)
  const [endDate, setEndDate] = useState(vacation.endDate)
  const [reason, setReason] = useState(vacation.reason ?? '')
  const [validationError, setValidationError] = useState<string | null>(null)
  const updateVacation = useUpdateVacation()
  useUnsavedWork(
    startDate !== vacation.startDate || endDate !== vacation.endDate || reason !== (vacation.reason ?? ''),
  )

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()

    if (endDate < startDate) {
      setValidationError('Data końca nie może być wcześniejsza niż data początku.')
      return
    }

    setValidationError(null)
    updateVacation.mutate(
      {
        vacationId: vacation.id,
        payload: { startDate, endDate, reason: reason.trim() === '' ? null : reason.trim() },
      },
      { onSuccess: onDone },
    )
  }

  return (
    <li className="rounded-lg bg-surface-raised p-3">
      <form onSubmit={handleSubmit} className="flex flex-col gap-2">
        <div className="flex flex-wrap gap-2">
          <DatePicker label="Początek urlopu" value={startDate} onChange={setStartDate} className="flex-1" />
          <DatePicker label="Koniec urlopu" value={endDate} onChange={setEndDate} className="flex-1" />
        </div>

        <Input
          aria-label="Powód"
          maxLength={200}
          placeholder="Powód (opcjonalnie)"
          value={reason}
          onChange={(event) => setReason(event.target.value)}
        />

        {validationError !== null && <p className="text-sm text-danger-400">{validationError}</p>}
        {updateVacation.isError && <p className="text-sm text-danger-400">Nie udało się zapisać zmian.</p>}

        <div className="flex gap-2">
          <Button type="submit" isLoading={updateVacation.isPending}>
            Zapisz
          </Button>
          <Button variant="secondary" onClick={onDone}>
            Anuluj
          </Button>
        </div>
      </form>
    </li>
  )
}
