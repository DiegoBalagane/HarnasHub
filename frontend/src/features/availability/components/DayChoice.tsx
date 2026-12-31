import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Icon } from '../../../components/ui/Icon'
import { Textarea } from '../../../components/ui/Input'
import { StatusChoice } from '../../../components/ui/StatusChoice'
import { useUnsavedWork } from '../../../components/useUnsavedWork'
import type { DayEntry } from '../../../services/availabilityApi'
import { choiceOf } from '../choice'
import { useSetDayAvailability } from '../hooks/useAvailability'
import { dayPayload, savedHours, type DayAnswer } from '../hours'
import { pillView } from '../weekModel'
import { HoursPicker } from './HoursPicker'

interface DayChoiceProps {
  /** Day being declared, as yyyy-MM-dd. */
  date: string
  entry: DayEntry | undefined
  /** Accessible name of the two buttons, e.g. "Dostępność na dziś". */
  label: string
  size?: 'sm' | 'md'
  /** Keeps the hours of an available day open (the cell editor of the team grid). */
  alwaysShowHours?: boolean
  /** One line per day: the note is an icon next to the answers and the saved hours are shown by the caller. */
  compact?: boolean
  /** A past day: shows the answer, cannot change it. */
  disabled?: boolean
}

/** The answer for one day: "Niedostępny" saves at once, "Dostępny" saves only after the hours or "Cały dzień". */
export function DayChoice({
  date,
  entry,
  label,
  size,
  alwaysShowHours = false,
  compact = false,
  disabled = false,
}: DayChoiceProps) {
  const setDay = useSetDayAvailability()
  // The saved answer the hours were opened for; any change of the saved answer closes them.
  const [openedFor, setOpenedFor] = useState<string | null>(null)
  const [draftNote, setDraftNote] = useState<string | null>(null)
  useUnsavedWork(draftNote !== null && draftNote !== (entry?.note ?? ''))

  if (entry?.isVacation) {
    return (
      <p className="flex min-h-11 items-center gap-2 text-sm text-status-vacation">
        <Icon name="suitcase" className="h-4 w-4" /> Urlop
      </p>
    )
  }

  const signature = `${entry?.status}|${entry?.from}|${entry?.to}`
  const isOpened = !disabled && openedFor === signature
  const saved = savedHours(entry)
  const value = isOpened ? 'Available' : choiceOf(entry?.status)
  const isPending = isOpened && choiceOf(entry?.status) !== 'Available'
  const showHours = !disabled && (isOpened || (alwaysShowHours && value === 'Available'))
  const savedNote = entry?.note ?? ''
  const note = draftNote ?? savedNote
  const hasAnswer = !disabled && choiceOf(entry?.status) !== null

  function save(answer: DayAnswer) {
    setOpenedFor(null)
    setDay.mutate(dayPayload(date, answer, note.trim() === '' ? null : note.trim()))
  }

  /** Saves the note and leaves the answer as it is stored. */
  function saveNote() {
    if (note !== savedNote) {
      const answer: DayAnswer = saved ?? 'off'
      setDay.mutate(dayPayload(date, answer, note.trim() === '' ? null : note.trim()))
    }
    setDraftNote(null)
  }

  const choice = (
    <StatusChoice
      label={label}
      value={value}
      pending={isPending}
      disabled={disabled}
      size={size}
      onChange={(next) => {
        if (next === 'Unavailable') save('off')
        else setOpenedFor(signature)
      }}
    />
  )

  return (
    <div className="flex min-w-0 flex-col gap-2">
      {compact ? (
        <div className="flex min-w-0 items-center gap-2">
          {choice}
          <button
            type="button"
            disabled={!hasAnswer}
            aria-label={savedNote === '' ? `Dodaj notatkę: ${label}` : `Zmień notatkę: ${label}`}
            title={savedNote === '' ? 'Dodaj notatkę' : savedNote}
            onClick={() => setDraftNote((current) => (current === null ? savedNote : null))}
            className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-lg hover:bg-surface-raised disabled:invisible ${
              savedNote === '' ? 'text-text-muted' : 'bg-primary-500/15 text-primary-300'
            }`}
          >
            <Icon name="note" className="h-4 w-4" />
          </button>
        </div>
      ) : (
        choice
      )}

      {showHours && (
        <div
          className={`flex flex-col gap-2 ${isPending ? 'rounded-lg border border-dashed border-warning-500 p-2' : ''}`}
        >
          <HoursPicker saved={saved} onSave={save} />
          {isOpened && !alwaysShowHours && (
            <Button variant="ghost" onClick={() => setOpenedFor(null)}>
              Anuluj
            </Button>
          )}
        </div>
      )}

      {!compact && hasAnswer && (
        <div className="flex min-w-0 flex-wrap items-center gap-x-4">
          {saved !== null && !showHours && (
            <button
              type="button"
              onClick={() => setOpenedFor(signature)}
              className="min-h-11 text-sm text-text-muted underline"
            >
              {pillView(entry).text} · zmień godziny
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

      {hasAnswer && draftNote !== null && (
        <form
          className="flex flex-col gap-2"
          onSubmit={(event) => {
            event.preventDefault()
            saveNote()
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
          <div className="grid grid-cols-2 gap-2">
            <Button type="submit" variant="secondary">
              Zapisz
            </Button>
            <Button variant="ghost" onClick={() => setDraftNote(null)}>
              Anuluj
            </Button>
          </div>
        </form>
      )}
    </div>
  )
}
