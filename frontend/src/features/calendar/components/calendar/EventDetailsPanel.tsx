import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Button } from '../../../../components/ui/Button'
import { Sheet } from '../../../../components/ui/Sheet'
import type { CalendarEvent } from '../../../../services/calendarApi'
import { useIsCoachOrManager } from '../../../auth/hooks/useIsCoachOrManager'
import { opponentProfilePath } from '../../../opponents/paths'
import { useDeleteEvent, useUpdateEvent } from '../../hooks/useCalendar'
import { eventTypeColors, eventTypeLabels } from '../../labels'
import { EventDetails } from '../EventDetails'
import { EventForm } from '../EventForm'
import { Icon } from '../../../../components/ui/Icon'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'full', timeStyle: 'short' })
const timeFormatter = new Intl.DateTimeFormat('pl-PL', { timeStyle: 'short' })

interface EventDetailsPanelProps {
  event: CalendarEvent
  onClose: () => void
}

/** Sheet (bottom on phones, side on desktop) with an event's details, availability, game plan and veto; Coach/Manager can edit or delete it. */
export function EventDetailsPanel({ event, onClose }: EventDetailsPanelProps) {
  const canManage = useIsCoachOrManager()
  const updateEvent = useUpdateEvent()
  const deleteEvent = useDeleteEvent()
  const [isEditing, setIsEditing] = useState(false)
  const [isConfirmingDelete, setIsConfirmingDelete] = useState(false)

  return (
    <Sheet title={event.title} onClose={onClose}>
      <div className="flex flex-col gap-3">
        <p className={`text-xs font-medium ${eventTypeColors[event.type]}`}>{eventTypeLabels[event.type]}</p>

        {isEditing ? (
          <EventForm
            initialValues={{
              title: event.title,
              type: event.type,
              startsAtUtc: event.startsAtUtc,
              endsAtUtc: event.endsAtUtc,
              location: event.location,
              url: event.url,
              opponent: event.opponent,
            }}
            onSubmit={(payload) =>
              updateEvent.mutate({ eventId: event.id, payload }, { onSuccess: () => setIsEditing(false) })
            }
            onCancel={() => setIsEditing(false)}
            isPending={updateEvent.isPending}
            isError={updateEvent.isError}
            submitLabel="Zapisz zmiany"
          />
        ) : (
          <>
            <p className="text-sm text-text-muted">
              {dateFormatter.format(new Date(event.startsAtUtc))}
              {event.endsAtUtc ? ` – ${timeFormatter.format(new Date(event.endsAtUtc))}` : ''}
              {event.location ? ` · ${event.location}` : ''}
            </p>
            {event.url && (
              <a
                href={event.url}
                target="_blank"
                rel="noopener noreferrer"
                className="truncate text-sm text-info-400 hover:underline"
              >
                <Icon name="link" className="inline h-4 w-4 align-text-bottom" /> {event.url}
              </a>
            )}
            {event.opponent && (
              <Link
                to={opponentProfilePath(event.opponent)}
                className="text-sm text-primary-400 hover:underline"
              >
                <Icon name="opponents" className="inline h-4 w-4 align-text-bottom" /> vs {event.opponent} —
                profil rywala
              </Link>
            )}
            {event.opponent && (
              <Link
                to={`/match-sheet?event=${event.id}`}
                className="text-sm text-primary-400 hover:underline"
              >
                Ściąga na mecz
              </Link>
            )}

            {canManage && (
              <div className="flex flex-wrap items-center gap-2">
                <Button variant="secondary" size="sm" onClick={() => setIsEditing(true)}>
                  Edytuj
                </Button>
                {isConfirmingDelete ? (
                  <span className="flex flex-wrap items-center gap-2 text-xs text-text-muted">
                    Na pewno? Zniknie też dostępność zgłoszona przez wszystkich.
                    <Button
                      variant="danger"
                      size="sm"
                      disabled={deleteEvent.isPending}
                      onClick={() => deleteEvent.mutate({ eventId: event.id }, { onSuccess: onClose })}
                    >
                      {event.isInSeries ? 'Usuń tylko to' : 'Usuń'}
                    </Button>
                    {event.isInSeries && (
                      <Button
                        variant="danger"
                        size="sm"
                        disabled={deleteEvent.isPending}
                        onClick={() =>
                          deleteEvent.mutate(
                            { eventId: event.id, includeFollowing: true },
                            { onSuccess: onClose },
                          )
                        }
                      >
                        Usuń to i kolejne z cyklu
                      </Button>
                    )}
                    <Button variant="ghost" size="sm" onClick={() => setIsConfirmingDelete(false)}>
                      Anuluj
                    </Button>
                  </span>
                ) : (
                  <Button variant="ghost" size="sm" onClick={() => setIsConfirmingDelete(true)}>
                    Usuń
                  </Button>
                )}
              </div>
            )}

            <EventDetails event={event} />
          </>
        )}
      </div>
    </Sheet>
  )
}
