import { useState } from 'react'
import { Modal } from '../../../../components/Modal'
import { Button } from '../../../../components/ui/Button'
import type { MemberWeek } from '../../../../services/availabilityApi'
import { chipSelection, type BulkChip } from '../../bulkDays'
import { useSetDayAvailability } from '../../hooks/useAvailability'
import { dayPayload, type DayAnswer } from '../../hours'
import { entryFor, parseIsoDate, weekdayLabelFor } from '../../weekDates'
import { useUnsavedWork } from '../../../../components/useUnsavedWork'
import { BulkAnswer } from '../BulkAnswer'

const dayFormatter = new Intl.DateTimeFormat('pl-PL', { day: '2-digit', month: '2-digit' })
const chips: { id: BulkChip; label: string }[] = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'workdays', label: 'Dni robocze' },
  { id: 'weekend', label: 'Weekend' },
]

interface BulkAvailabilityDialogProps {
  member: MemberWeek
  /** All days of the shown week. */
  dates: string[]
  /** Subset that may be edited (not past, not on vacation) — also the default selection. */
  eligible: string[]
  onClose: () => void
}

/** One answer for many days of the shown week; saves each selected day through the regular per-day API and reports failures per day. */
export function BulkAvailabilityDialog({ member, dates, eligible, onClose }: BulkAvailabilityDialogProps) {
  const [selected, setSelected] = useState<string[]>(eligible)
  const [error, setError] = useState<string | null>(null)
  const [failedDays, setFailedDays] = useState<string[]>([])
  const [isSaving, setIsSaving] = useState(false)
  const { mutateAsync } = useSetDayAvailability()
  useUnsavedWork(selected.length !== eligible.length || isSaving)

  function toggle(date: string) {
    setSelected((current) =>
      current.includes(date) ? current.filter((value) => value !== date) : [...current, date],
    )
  }

  async function apply(answer: DayAnswer) {
    if (selected.length === 0) {
      setError('Zaznacz co najmniej jeden dzień.')
      return
    }

    setError(null)
    setIsSaving(true)
    const days = dates.filter((date) => selected.includes(date))
    const results = await Promise.allSettled(
      days.map((date) =>
        // Keep each day's existing note — a bulk change is about status, not about wiping notes.
        mutateAsync(dayPayload(date, answer, entryFor(member, date)?.note ?? null)),
      ),
    )
    setIsSaving(false)

    const failed = days.filter((_, index) => results[index].status === 'rejected')
    if (failed.length === 0) onClose()
    else {
      setFailedDays(failed)
      setSelected(failed)
      setError('Nie udało się zapisać części dni — zaznaczono tylko te, które trzeba ponowić.')
    }
  }

  return (
    <Modal title="Ustaw dla tygodnia" onClose={onClose}>
      <div className="flex flex-col gap-3">
        <div className="flex flex-wrap gap-1.5" aria-label="Szybki wybór dni">
          {chips.map((chip) => (
            <Button
              key={chip.id}
              size="sm"
              variant="secondary"
              onClick={() => setSelected(chipSelection(chip.id, eligible))}
            >
              {chip.label}
            </Button>
          ))}
        </div>

        <ul className="grid grid-cols-2 gap-1 sm:grid-cols-4">
          {dates.map((date) => {
            const isEligible = eligible.includes(date)
            const reason = entryFor(member, date)?.isVacation ? 'urlop' : 'minął'

            return (
              <li key={date}>
                <label className="flex min-h-11 items-center gap-1.5 text-sm text-text-muted has-[:disabled]:opacity-60">
                  <input
                    type="checkbox"
                    disabled={!isEligible}
                    checked={selected.includes(date)}
                    onChange={() => toggle(date)}
                  />
                  {weekdayLabelFor(date)} {dayFormatter.format(parseIsoDate(date))}
                  {!isEligible && <span className="text-xs">({reason})</span>}
                  {failedDays.includes(date) && <span className="text-xs text-danger-400">błąd</span>}
                </label>
              </li>
            )
          })}
        </ul>

        <BulkAnswer disabled={isSaving} onAnswer={(answer) => void apply(answer)} />

        {error !== null && <p className="text-sm text-danger-400">{error}</p>}

        <Button variant="ghost" onClick={onClose}>
          Anuluj
        </Button>
      </div>
    </Modal>
  )
}
