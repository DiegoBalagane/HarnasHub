import type { AvailabilityStatus, MemberAvailability } from '../../../services/calendarApi'
import type { OptimisticPatch } from '../../../services/optimistic'

/** Optimistic change of the current user's answer on one event. */
export function eventAnswerPatches(
  eventId: string,
  userId: string | null,
  status: AvailabilityStatus,
): OptimisticPatch[] {
  return [
    {
      queryKey: ['calendar', 'events', eventId, 'availability'],
      apply: (members: MemberAvailability[]) =>
        members.map((member) => (member.userId === userId ? { ...member, status, fromDay: false } : member)),
      restore: (current: MemberAvailability[], base: MemberAvailability[]) =>
        current.map((member) =>
          member.userId === userId ? (base.find((old) => old.userId === userId) ?? member) : member,
        ),
    },
  ]
}
