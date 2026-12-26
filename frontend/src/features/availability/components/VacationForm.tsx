import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { DatePicker } from '../../../components/ui/DateTimePicker'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { useSetVacation } from '../hooks/useAvailability'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface VacationFormProps {
  /** Called after a successful submit — e.g. to close the modal hosting this form. */
  onDone?: () => void
}

/** Form for adding a time-off range for the signed-in user. */
export function VacationForm({ onDone }: VacationFormProps) {
  const [startDate, setStartDate] = useState('')
  const [endDate, setEndDate] = useState('')
  const [reason, setReason] = useState('')
  const [validationError, setValidationError] = useState<string | null>(null)
  const setVacation = useSetVacation()
  useUnsavedWork(startDate !== '' || endDate !== '' || reason !== '')

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()

    if (endDate < startDate) {
      setValidationError('Data końca nie może być wcześniejsza niż data początku.')
      return
    }

    setValidationError(null)
    setVacation.mutate(
      { startDate, endDate, reason: reason.trim() === '' ? null : reason.trim() },
      {
        onSuccess: () => {
          setStartDate('')
          setEndDate('')
          setReason('')
          onDone?.()
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <div className="flex flex-wrap gap-3">
        <DatePicker label="Początek urlopu" value={startDate} onChange={setStartDate} className="flex-1" />
        <DatePicker label="Koniec urlopu" value={endDate} onChange={setEndDate} className="flex-1" />
      </div>

      <Field label="Powód (opcjonalnie)">
        {(control) => (
          <Input {...control} maxLength={200} value={reason} onChange={(e) => setReason(e.target.value)} />
        )}
      </Field>

      {validationError !== null && <p className="text-sm text-danger-400">{validationError}</p>}
      {setVacation.isError && <p className="text-sm text-danger-400">Nie udało się dodać urlopu.</p>}

      <Button type="submit" className="self-start" isLoading={setVacation.isPending}>
        Dodaj urlop
      </Button>
    </form>
  )
}
