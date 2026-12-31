import { Badge, type BadgeTone } from '../../../components/ui/Badge'
import type { IconName } from '../../../components/ui/iconPaths'
import { SectionLoading } from '../../../components/ui/SectionStates'
import { StatusChoice } from '../../../components/ui/StatusChoice'
import type { MemberAvailability } from '../../../services/calendarApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useEventAvailability, useSetAvailability } from '../hooks/useCalendar'
import { availabilityLabels } from '../labels'

const badges: Record<MemberAvailability['status'], { tone: BadgeTone; icon?: IconName }> = {
  Available: { tone: 'success', icon: 'check' },
  Maybe: { tone: 'warning', icon: 'minus' },
  Unavailable: { tone: 'danger', icon: 'close' },
  NotSet: { tone: 'neutral' },
}

/** The viewer's one-tap answer for an event (their day status until they answer) and everyone else's; the coach only reads. */
export function AvailabilityPicker({ eventId }: { eventId: string }) {
  const userId = useAuthStore((state) => state.userId)
  const { data: members, isLoading } = useEventAvailability(eventId, true)
  const setAvailability = useSetAvailability(eventId)
  const isCoach = useAuthStore((state) => state.isCoach)
  const me = members?.find((member) => member.userId === userId)

  return (
    <div className="flex flex-col gap-3 border-t border-surface-border pt-3">
      {!isCoach && (
        <StatusChoice
          label="Twoja odpowiedź"
          value={me?.status === 'Available' || me?.status === 'Unavailable' ? me.status : null}
          onChange={(status) => setAvailability.mutate(status)}
        />
      )}
      {me?.fromDay && (
        <p className="text-xs text-text-muted">Z Twojej dostępności na ten dzień. Wybierz, aby zmienić.</p>
      )}

      {isLoading ? (
        <SectionLoading label="Ładowanie dostępności…" compact />
      ) : (
        <ul className="flex flex-col gap-1">
          {members?.map((member) => (
            <li key={member.userId} className="flex items-center justify-between gap-2 text-sm">
              <span className="min-w-0 truncate">{member.inGameNickname ?? member.displayName}</span>
              <span className="flex shrink-0 items-center gap-1">
                {member.fromDay && (
                  <span className="text-xs text-text-muted" title="Z dostępności na ten dzień">
                    z grafiku
                  </span>
                )}
                <Badge {...badges[member.status]}>{availabilityLabels[member.status]}</Badge>
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
