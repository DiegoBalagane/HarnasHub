import type { TeamMember, TeamRole } from '../../services/rosterApi'
import { teamRoleLabels } from '../roster/labels'

/** Who a tactic point is for: one player, one role, or nobody in particular. */
export interface PointAssignee {
  assignedUserId?: string | null
  assignedRole?: TeamRole | null
}

/** The select value of an assignee: "user:<id>", "role:<name>" or empty. */
export function assigneeValue({ assignedUserId, assignedRole }: PointAssignee): string {
  if (assignedUserId) return `user:${assignedUserId}`
  return assignedRole ? `role:${assignedRole}` : ''
}

export function parseAssignee(value: string): Required<PointAssignee> {
  const [kind, id] = value.split(':')
  return {
    assignedUserId: kind === 'user' ? id : null,
    assignedRole: kind === 'role' ? (id as TeamRole) : null,
  }
}

/** The name shown for an assignee; null when there is none or the player is gone. */
export function assigneeLabel(
  { assignedUserId, assignedRole }: PointAssignee,
  roster: TeamMember[] | undefined,
): string | null {
  if (assignedRole) return teamRoleLabels[assignedRole]
  const member = roster?.find((candidate) => candidate.id === assignedUserId)
  return member ? (member.inGameNickname ?? member.displayName) : null
}
