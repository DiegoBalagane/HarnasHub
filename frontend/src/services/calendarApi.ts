import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type EventType = 'Training' | 'PickupGame' | 'Match' | 'Tournament' | 'Scrim'
export type AvailabilityStatus = 'Available' | 'Maybe' | 'Unavailable'

export interface CalendarEvent {
  id: string
  title: string
  type: EventType
  startsAtUtc: string
  /** Optional end time, for an event with a real duration (e.g. a training block) rather than a single moment. */
  endsAtUtc: string | null
  location: string | null
  /** Optional link to the match/stream/lobby, shown as a clickable link instead of jammed into location. */
  url: string | null
  notes: string | null
  /** Opposing team for a match-like event, null otherwise — links to that opponent's profile. */
  opponent: string | null
  /** Created as part of a weekly series. */
  isInSeries?: boolean
}

export interface MemberAvailability {
  userId: string
  displayName: string
  inGameNickname: string | null
  status: AvailabilityStatus | 'NotSet'
  /** True when the status comes from the day declaration or a vacation, not from an answer to this event. */
  fromDay?: boolean
}

/** What the calendar subscription link is built from. */
export interface CalendarFeedToken {
  userId: string
  token: string
}

export type Weekday = 'Sunday' | 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday'

export interface CreateEventPayload {
  /** Weekdays of a weekly series (create only); absent for a single event. */
  repeatOn?: Weekday[]
  repeatWeeks?: number
  title: string
  type: EventType
  startsAtUtc: string
  endsAtUtc?: string | null
  location?: string
  url?: string
  notes?: string
  opponent?: string | null
}

export type UpdateEventPayload = CreateEventPayload

export const calendarApi = {
  getFeedToken: () => apiClient.get<CalendarFeedToken>(API_ENDPOINTS.calendar.feedToken),
  /** Kills the current link and returns the data of a new one. */
  revokeFeedToken: () => apiClient.post<CalendarFeedToken>(API_ENDPOINTS.calendar.feedToken, {}),
  getUpcomingEvents: (includePast?: boolean) =>
    apiClient.get<CalendarEvent[]>(
      includePast ? `${API_ENDPOINTS.calendar.events}?includePast=true` : API_ENDPOINTS.calendar.events,
    ),
  createEvent: (payload: CreateEventPayload) =>
    apiClient.post<CalendarEvent>(API_ENDPOINTS.calendar.events, payload),
  /** Coach/Manager only — e.g. to fix a wrong date/time after the fact. */
  updateEvent: (eventId: string, payload: UpdateEventPayload) =>
    apiClient.put<CalendarEvent>(API_ENDPOINTS.calendar.event(eventId), payload),
  /** Coach/Manager only; also clears everyone's declared availability for that event. */
  deleteEvent: (eventId: string, includeFollowing = false) =>
    apiClient.delete<void>(
      `${API_ENDPOINTS.calendar.event(eventId)}${includeFollowing ? '?includeFollowing=true' : ''}`,
    ),
  getEventAvailability: (eventId: string) =>
    apiClient.get<MemberAvailability[]>(API_ENDPOINTS.calendar.availability(eventId)),
  setAvailability: (eventId: string, status: AvailabilityStatus) =>
    apiClient.post<void>(API_ENDPOINTS.calendar.availability(eventId), { status }),
}
