import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { DateTimePicker } from '../../../components/ui/DateTimePicker'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { isoUtcToLocalValue, localValueToIsoUtc } from '../../../components/ui/dateTime'
import type { CreateEventPayload, EventType } from '../../../services/calendarApi'
import { OpponentNameInput } from '../../opponents/components/OpponentNameInput'
import { eventTypeLabels } from '../labels'
import { noRepeat, repeatPayload } from '../repeat'
import { RepeatFields } from './RepeatFields'

const eventTypes: EventType[] = ['Training', 'PickupGame', 'Match', 'Tournament', 'Scrim']
/** Event types played against a specific opposing team — only these get an opponent field. */
const opponentEventTypes: EventType[] = ['Match', 'Tournament', 'Scrim']
const opponentClass =
  'min-h-11 w-full rounded-lg border border-control-border bg-surface-raised px-3 text-base text-text lg:text-sm'

export interface EventFormInitialValues {
  title: string
  type: EventType
  startsAtUtc: string
  endsAtUtc: string | null
  location: string | null
  url: string | null
  opponent: string | null
}

interface EventFormProps {
  initialValues?: EventFormInitialValues
  onSubmit: (payload: CreateEventPayload) => void
  onCancel?: () => void
  isPending: boolean
  isError: boolean
  submitLabel: string
  /** Offers a weekly series; only for new events. */
  allowRepeat?: boolean
}

/** Shared title/type/time/location/link fields for both creating and editing a calendar event. */
export function EventForm({
  initialValues,
  onSubmit,
  onCancel,
  isPending,
  isError,
  submitLabel,
  allowRepeat = false,
}: EventFormProps) {
  const [repeat, setRepeat] = useState(noRepeat)
  const [title, setTitle] = useState(initialValues?.title ?? '')
  const [type, setType] = useState<EventType>(initialValues?.type ?? 'Training')
  const [startsAt, setStartsAt] = useState(isoUtcToLocalValue(initialValues?.startsAtUtc))
  const [endsAt, setEndsAt] = useState(isoUtcToLocalValue(initialValues?.endsAtUtc))
  const [location, setLocation] = useState(initialValues?.location ?? '')
  const [url, setUrl] = useState(initialValues?.url ?? '')
  const [opponent, setOpponent] = useState(initialValues?.opponent ?? '')
  const hasOpponent = opponentEventTypes.includes(type)

  const fieldsSnapshot = JSON.stringify([title, type, startsAt, endsAt, location, url, opponent, repeat])
  const [initialSnapshot] = useState(fieldsSnapshot)
  useModalGuard({ isBusy: isPending, isDirty: fieldsSnapshot !== initialSnapshot })

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    onSubmit({
      title,
      type,
      startsAtUtc: localValueToIsoUtc(startsAt) ?? new Date().toISOString(),
      endsAtUtc: localValueToIsoUtc(endsAt),
      location: location || undefined,
      url: url || undefined,
      opponent: hasOpponent && opponent.trim() ? opponent : null,
      ...repeatPayload(repeat),
    })
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full max-w-xl flex-col gap-3">
      <Field label="Tytuł">
        {(control) => (
          <Input {...control} required value={title} onChange={(e) => setTitle(e.target.value)} />
        )}
      </Field>
      <Field label="Rodzaj">
        {(control) => (
          <Select {...control} value={type} onChange={(e) => setType(e.target.value as EventType)}>
            {eventTypes.map((eventType) => (
              <option key={eventType} value={eventType}>
                {eventTypeLabels[eventType]}
              </option>
            ))}
          </Select>
        )}
      </Field>

      <div className="flex flex-wrap gap-3">
        <div className="flex flex-1 flex-col gap-1 text-sm font-medium">
          Początek
          <DateTimePicker
            label="Początek"
            placeholder="Wybierz termin"
            value={startsAt}
            onChange={setStartsAt}
          />
        </div>
        <div className="flex flex-1 flex-col gap-1 text-sm font-medium">
          Koniec (opcjonalnie)
          <DateTimePicker
            label="Koniec"
            placeholder="Brak końca"
            clearable
            value={endsAt}
            onChange={setEndsAt}
          />
        </div>
      </div>

      {allowRepeat && (
        <RepeatFields
          value={repeat}
          onChange={setRepeat}
          startDay={startsAt ? new Date(startsAt).getDay() : new Date().getDay()}
        />
      )}

      {hasOpponent && (
        <OpponentNameInput
          value={opponent}
          onChange={setOpponent}
          placeholder="Rywal (opcjonalnie) — podepnie profil rywala"
          className={opponentClass}
        />
      )}

      <Field label="Lokalizacja (opcjonalnie)">
        {(control) => <Input {...control} value={location} onChange={(e) => setLocation(e.target.value)} />}
      </Field>
      <Field label="Link do meczu lub streamu (opcjonalnie)">
        {(control) => <Input {...control} type="url" value={url} onChange={(e) => setUrl(e.target.value)} />}
      </Field>

      {isError && <p className="text-sm text-danger-400">Nie udało się zapisać wydarzenia.</p>}

      <div className="flex gap-2">
        <Button type="submit" isLoading={isPending} disabled={startsAt === ''}>
          {submitLabel}
        </Button>
        {onCancel && (
          <Button variant="secondary" onClick={onCancel}>
            Anuluj
          </Button>
        )}
      </div>
    </form>
  )
}
