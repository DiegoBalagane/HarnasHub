import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  calendarApi,
  type AvailabilityStatus,
  type CreateEventPayload,
  type UpdateEventPayload,
} from '../../../services/calendarApi'
import { useOptimisticMutation } from '../../../services/optimistic'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { eventAnswerPatches } from './eventAnswerPatches'

/** Fetches every upcoming event, soonest first — or, with includePast, every event ever logged, most recent first. */
export function useUpcomingEvents(includePast = false) {
  return useQuery({
    queryKey: ['calendar', 'events', includePast],
    queryFn: () => calendarApi.getUpcomingEvents(includePast),
  })
}

/** Creates a new event and refreshes the events list and dashboard. */
export function useCreateEvent() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: CreateEventPayload) => calendarApi.createEvent(payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['calendar', 'events'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Edits an existing event (e.g. to fix a wrong time) and refreshes the events list and dashboard. */
export function useUpdateEvent() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ eventId, payload }: { eventId: string; payload: UpdateEventPayload }) =>
      calendarApi.updateEvent(eventId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['calendar', 'events'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Deletes an event and refreshes the events list and dashboard. */
export function useDeleteEvent() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ eventId, includeFollowing }: { eventId: string; includeFollowing?: boolean }) =>
      calendarApi.deleteEvent(eventId, includeFollowing),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['calendar', 'events'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Fetches every team member's availability for one event. */
export function useEventAvailability(eventId: string, enabled: boolean) {
  return useQuery({
    queryKey: ['calendar', 'events', eventId, 'availability'],
    queryFn: () => calendarApi.getEventAvailability(eventId),
    enabled,
  })
}

/** Declares the current user's answer for an event: visible at once, rolled back if saving fails. */
export function useSetAvailability(eventId: string) {
  return useOptimisticMutation<AvailabilityStatus>({
    name: `event-answer-${eventId}`,
    mutationFn: (status) => calendarApi.setAvailability(eventId, status),
    itemId: () => eventId,
    patches: (status) => eventAnswerPatches(eventId, useAuthStore.getState().userId, status),
    invalidate: [['calendar', 'events', eventId, 'availability']],
    errorMessage: 'Nie udało się zapisać odpowiedzi. Przywrócono poprzednią.',
  })
}
