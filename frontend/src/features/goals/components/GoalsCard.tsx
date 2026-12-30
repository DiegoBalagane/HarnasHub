import { useState } from 'react'
import { Card } from '../../../components/ui/Card'
import { Select } from '../../../components/ui/Input'
import { SectionLoading } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster } from '../../roster/hooks/useRoster'
import type { TeamMember } from '../../../services/rosterApi'
import { PlayerGoals } from './PlayerGoals'
import { TeamGoals } from './TeamGoals'

const mine = 'mine'
const team = 'team'

/** The server takes goals for the squad only: no Guests and no coach, one in the main five included. */
function canHaveGoals(member: Pick<TeamMember, 'role' | 'isCoach'>): boolean {
  return member.role !== 'Guest' && !member.isCoach
}

/** "Nad czym pracuję": goals with progress over the latest matches; the staff can pick any player or the whole
 * team. A coach has no goals of their own, so they start on the team. */
export function GoalsCard() {
  const canManage = useIsCoachOrManager()
  const ownId = useAuthStore((state) => state.userId)
  const isCoach = useAuthStore((state) => state.isCoach)
  const [picked, setPicked] = useState<string | null>(null)
  const { data: roster, isPending: isRosterPending } = useRoster()

  const me = roster?.find((member) => member.id === ownId)
  const hasOwnGoals = !me || canHaveGoals(me)
  const view = canManage ? (picked ?? (hasOwnGoals ? mine : team)) : mine
  // Only a coach's starting view depends on the roster, so nobody else waits for it.
  const isChoosingView = canManage && isCoach && picked === null && isRosterPending
  const players = (roster ?? [])
    .filter(canHaveGoals)
    .map((member) => ({ id: member.id, name: member.inGameNickname ?? member.displayName }))

  return (
    <Card className="flex w-full flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="font-semibold">Cele</h2>
        {canManage && !isChoosingView && (
          <Select
            aria-label="Czyje cele"
            className="!w-auto"
            value={view}
            onChange={(event) => setPicked(event.target.value)}
          >
            {hasOwnGoals && <option value={mine}>Moje</option>}
            <option value={team}>Drużyna</option>
            {players.map((player) => (
              <option key={player.id} value={player.id}>
                {player.name}
              </option>
            ))}
          </Select>
        )}
      </div>

      {isChoosingView ? (
        <SectionLoading label="Ładowanie celów…" compact />
      ) : view === team ? (
        <TeamGoals players={players} />
      ) : (
        <PlayerGoals userId={view === mine ? null : view} />
      )}
    </Card>
  )
}
