import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { TimeRangePicker } from '../../../components/ui/DateTimePicker'
import { Icon } from '../../../components/ui/Icon'
import { Textarea } from '../../../components/ui/Input'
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
  /** Shows the hour pickers right away for "Częściowo" (the cell editor of the team grid). */
  alwaysShowHours?: boolean
}

/** One-tap availability for one day; "Częściowo" opens the hours, the note field opens only on request. */
export function DayChoice({ date, entry, label, size, alwaysShowHours = false }: DayChoiceProps) {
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
  const savedNote = entry?.note ?? ''
  const note = draftNote ?? savedNote

  function save(choice: ChoiceValue, range = { from, to }, nextNote = note) {
    const partial = choice === 'Maybe'
    if (partial && range.from >= range.to) {
      setError('Godzina od musi być wcześniejsza niż godzina do.')
      return false
    }
    setError(null)
    setDay.mutate({
      date,
      status: statusOfChoice[choice],
      availableFromLocal: partial ? range.from : null,
      availableToLocal: partial ? range.to : null,
      note: nextNote.trim() === '' ? null : nextNote.trim(),
    })
    return true
  }

  const showHours = isPartial && (isExpanded || alwaysShowHours)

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

      {showHours && <TimeRangePicker from={from} to={to} onChange={(range) => save('Maybe', range)} />}

      {value !== null && (
        <div className="flex min-w-0 flex-wrap items-center gap-x-4">
          {isPartial && !showHours && (
            <button
              type="button"
              onClick={() => setIsExpanded(true)}
              className="min-h-11 text-sm text-text-muted underline"
            >
              {from}–{to} · zmień godziny
            </button>
          )}
          {draftNote === null && savedNote === '' && (
            <button
              type="button"
              onClick={() => setDraftNote('')}
              className="flex min-h-11 items-center gap-1.5 text-sm text-text-muted hover:text-primary-300"
            >
              <Icon name="note" className="h-4 w-4" /> Dodaj notatkę
            </button>
          )}
          {draftNote === null && savedNote !== '' && (
            <button
              type="button"
              onClick={() => setDraftNote(savedNote)}
              title="Zmień notatkę"
              className="flex min-h-11 w-full min-w-0 items-start gap-1.5 py-2 text-left text-sm hover:text-primary-300"
            >
              <Icon name="note" className="mt-0.5 h-4 w-4 shrink-0 text-primary-300" />
              <span className="min-w-0 break-words whitespace-pre-wrap">{savedNote}</span>
              <Icon name="edit" className="mt-0.5 ml-auto h-4 w-4 shrink-0 text-text-muted" />
            </button>
          )}
        </div>
      )}

      {value !== null && draftNote !== null && (
        <form
          className="flex flex-col gap-2"
          onSubmit={(event) => {
            event.preventDefault()
            if (note === savedNote || save(value, undefined, note)) setDraftNote(null)
          }}
        >
          <Textarea
            aria-label="Notatka"
            autoFocus
            maxLength={300}
            placeholder="Np. będę po 21:00"
            value={note}
            onChange={(event) => setDraftNote(event.target.value)}
          />
          <div className="flex gap-2">
            <Button type="submit" variant="secondary">
              Zapisz
            </Button>
            <Button variant="ghost" onClick={() => setDraftNote(null)}>
              Anuluj
            </Button>
          </div>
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
