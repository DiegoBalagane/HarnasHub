import { Badge } from '../../../components/ui/Badge'
import { Card } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { TeamMember } from '../../../services/rosterApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useRoster } from '../hooks/useRoster'
import { isCoachLabel, squadLabel } from '../labels'
import { TeamRoleBadges, TeamRolesEditor } from './TeamRolesEditor'

/** One card per member: nickname, roster slot, Coach badge and in-game roles (editable by Coach/Manager). */
export function RosterList() {
  const { data: roster, isPending, isError } = useRoster()
  const canManageTeamRoles = useIsCoachOrManager()

  if (isPending) return <SectionLoading label="Ładowanie składu…" />
  if (isError) return <SectionError message="Nie udało się pobrać składu drużyny." />

  return (
    <ul className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
      {roster
        .filter((member) => member.role !== 'Guest')
        // Starters first, then the bench, then the coach — the same order as on the board.
        .sort((left, right) => squadRank(left) - squadRank(right))
        .map((member) => (
          <li key={member.id} className="min-w-0">
            <Card className="flex h-full flex-col gap-2">
              <MemberName member={member} />
              <div className="flex flex-wrap items-center gap-1">
                {squadLabel(member) && <Badge>{squadLabel(member)}</Badge>}
                {member.isCoach && <Badge tone="info">{isCoachLabel}</Badge>}
                {!canManageTeamRoles && <TeamRoleBadges member={member} />}
              </div>
              {canManageTeamRoles && <TeamRolesEditor member={member} />}
            </Card>
          </li>
        ))}
    </ul>
  )
}

function squadRank(member: TeamMember) {
  if (member.rosterSlot === 'Main') return 0
  if (member.rosterSlot === 'Bench') return 1
  return member.isCoach ? 3 : 2
}

/** The in-game nickname as the primary name, the Discord name as a secondary hint. */
function MemberName({ member }: { member: TeamMember }) {
  const primaryName = member.inGameNickname ?? member.displayName
  const showsDiscordName = member.inGameNickname !== null && member.inGameNickname !== member.displayName

  return (
    <div className="flex min-w-0 items-center gap-3">
      {member.avatarUrl && <img src={member.avatarUrl} alt="" className="h-10 w-10 shrink-0 rounded-full" />}
      <div className="flex min-w-0 flex-col">
        <span className="truncate font-semibold" title={primaryName}>
          {primaryName}
        </span>
        {showsDiscordName && (
          <span className="truncate text-sm text-text-muted" title="Nazwa z Discorda">
            {member.displayName}
          </span>
        )}
      </div>
    </div>
  )
}
