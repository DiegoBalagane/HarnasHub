import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { TimeRangePicker } from '../../../components/ui/DateTimePicker'
import { Icon } from '../../../components/ui/Icon'
import { Input } from '../../../components/ui/Input'
import { StatusChoice, type ChoiceValue } from '../../../components/ui/StatusChoice'
import type { DayEntry } from '../../../services/availabilityApi'
import { choiceOf, statusOfChoice } from '../choice'
import { useSetDayAvailability } from '../hooks/useAvailability'
import { toShortTime } from '../weekDates'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

const defaultRange = { from: '18:00', to: '22:00' }

interface DayChoiceProps {
  /** Day being declared, as yyyy-MM-dd. */
  date: string
  entry: DayEntry | undefined
  /** Accessible name of the three buttons, e.g. "Dostępność na dziś". */
  label: string
  size?: 'sm' | 'md'
  /** Keeps the note field open for any declared status (the cell editor of the team grid). */
  alwaysShowNote?: boolean
}

/** One-tap availability for one day; "Częściowo" opens the hours and a note underneath. */
export function DayChoice({ date, entry, label, size, alwaysShowNote = false }: DayChoiceProps) {
  const setDay = useSetDayAvailability()
  const [isExpanded, setIsExpanded] = useState(false)
  const [draftNote, setDraftNote] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  useUnsavedWork(draftNote !== null && draftNote !== (entry?.note ?? ''))

  if (entry?.isVacation) {
    return (
      <p className="flex min-h-11 items-center gap-2 text-sm text-status-vacation">
        <Icon name="suitcase" className="h-4 w-4" /> Urlop
      </p>
    )
  }

  const value = choiceOf(entry?.status)
  const isPartial = value === 'Maybe'
  const from = toShortTime(entry?.from ?? null) ?? defaultRange.from
  const to = toShortTime(entry?.to ?? null) ?? defaultRange.to
  const note = draftNote ?? entry?.note ?? ''

  function save(choice: ChoiceValue, range = { from, to }, nextNote = note) {
    const partial = choice === 'Maybe'
    if (partial && range.from >= range.to) {
      setError('Godzina od musi być wcześniejsza niż godzina do.')
      return
    }
    setError(null)
    setDay.mutate({
      date,
      status: statusOfChoice[choice],
      availableFromLocal: partial ? range.from : null,
      availableToLocal: partial ? range.to : null,
      note: nextNote.trim() === '' ? null : nextNote.trim(),
    })
  }

  const showHours = isPartial && (isExpanded || alwaysShowNote)
  const showNote = value !== null && (alwaysShowNote || showHours)

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <StatusChoice
        label={label}
        value={value}
        size={size}
        onChange={(choice) => {
          setIsExpanded(choice === 'Maybe')
          save(choice)
        }}
      />

      {isPartial && !showHours && (
        <button
          type="button"
          onClick={() => setIsExpanded(true)}
          className="min-h-11 self-start text-sm text-text-muted underline"
        >
          {from}–{to} · zmień godziny i notatkę
        </button>
      )}

      {showHours && <TimeRangePicker from={from} to={to} onChange={(range) => save('Maybe', range)} />}

      {showNote && (
        <form
          className="flex gap-2"
          onSubmit={(event) => {
            event.preventDefault()
            save(value, undefined, note)
            setDraftNote(null)
          }}
        >
          <Input
            aria-label="Notatka"
            maxLength={300}
            placeholder="Notatka (opcjonalnie)"
            value={note}
            onChange={(event) => setDraftNote(event.target.value)}
          />
          <Button type="submit" variant="secondary" disabled={note === (entry?.note ?? '')}>
            Zapisz
          </Button>
        </form>
      )}

      {error !== null && (
        <p role="alert" className="text-sm text-danger-400">
          {error}
        </p>
      )}
    </div>
  )
}
