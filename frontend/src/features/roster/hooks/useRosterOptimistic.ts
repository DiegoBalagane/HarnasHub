import { useOptimisticMutation } from '../../../services/optimistic'
import { rosterApi, type PinColor, type RosterSlot, type TeamMember } from '../../../services/rosterApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'

/** Cache change of one field of one member, undone for that member only. */
function memberPatch<K extends keyof TeamMember>(userId: string | null, field: K, value: TeamMember[K]) {
  return [
    {
      queryKey: ['roster'],
      apply: (members: TeamMember[]) =>
        members.map((member) => (member.id === userId ? { ...member, [field]: value } : member)),
      restore: (current: TeamMember[], base: TeamMember[]) =>
        current.map((member) => {
          const previous = base.find((old) => old.id === userId)
          return member.id === userId && previous ? { ...member, [field]: previous[field] } : member
        }),
    },
  ]
}

/** Coach/Manager: moves a member between Main, Bench and unassigned; the card moves at once. */
export function useUpdateRosterSlot() {
  return useOptimisticMutation<{ userId: string; rosterSlot: RosterSlot | null }>({
    name: 'roster-slot',
    mutationFn: ({ userId, rosterSlot }) => rosterApi.updateRosterSlot(userId, rosterSlot),
    itemId: ({ userId }) => userId,
    patches: ({ userId, rosterSlot }) => memberPatch(userId, 'rosterSlot', rosterSlot),
    invalidate: [['roster'], ['availability']],
    errorMessage: 'Nie udało się przenieść zawodnika. Sprawdź, czy w głównym składzie jest miejsce.',
  })
}

/** Saves (or clears) the caller's own map-radar pin colour at once; only Main-roster players may. */
export function useUpdateOwnPinColor() {
  return useOptimisticMutation<PinColor | null>({
    name: 'own-pin-color',
    mutationFn: (pinColor) => rosterApi.updateMyPinColor(pinColor),
    itemId: () => 'me',
    patches: (pinColor) => memberPatch(useAuthStore.getState().userId, 'pinColor', pinColor),
    invalidate: [['roster'], ['map-strategy']],
    errorMessage: 'Nie udało się zapisać koloru. Przywrócono poprzedni.',
  })
}
