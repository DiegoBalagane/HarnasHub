import { useState } from 'react'
import { Modal } from '../../../components/Modal'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { Checkbox } from '../../../components/ui/Toggle'
import type { TeamMember, TeamRole } from '../../../services/rosterApi'
import { useUpdateSecondaryTeamRoles, useUpdateTeamRole } from '../hooks/useRoster'
import { teamRoleLabels, teamRoles } from '../labels'
import { Icon } from '../../../components/ui/Icon'

/** Read-only badges for a member's roles: the primary one first, then any backups. */
export function TeamRoleBadges({ member }: { member: TeamMember }) {
  return (
    <>
      {member.teamRole && <Badge tone="warning">{teamRoleLabels[member.teamRole]}</Badge>}
      {member.secondaryTeamRoles.map((role) => (
        <Badge key={role}>+{teamRoleLabels[role]}</Badge>
      ))}
    </>
  )
}

/** Coach/Manager dialog: one control for a member's whole set of in-game roles — check any that apply, star marks which is primary. */
export function TeamRolesEditor({ member }: { member: TeamMember }) {
  const [isOpen, setIsOpen] = useState(false)
  const updateTeamRole = useUpdateTeamRole()
  const updateSecondaryTeamRoles = useUpdateSecondaryTeamRoles()
  const isPending = updateTeamRole.isPending || updateSecondaryTeamRoles.isPending

  function setPrimary(role: TeamRole) {
    if (role === member.teamRole) return

    updateTeamRole.mutate({ userId: member.id, teamRole: role })

    const nextSecondary = member.secondaryTeamRoles.filter((existing) => existing !== role)
    // The role that was primary keeps applying to this member, just demoted to a backup role.
    const demoted = member.teamRole !== null ? [...nextSecondary, member.teamRole] : nextSecondary

    updateSecondaryTeamRoles.mutate({ userId: member.id, teamRoles: demoted })
  }

  function toggleActive(role: TeamRole, isChecked: boolean) {
    if (!isChecked) {
      if (role === member.teamRole) {
        updateTeamRole.mutate({ userId: member.id, teamRole: null })
      } else {
        updateSecondaryTeamRoles.mutate({
          userId: member.id,
          teamRoles: member.secondaryTeamRoles.filter((existing) => existing !== role),
        })
      }
      return
    }

    if (member.teamRole === null) {
      setPrimary(role)
    } else {
      updateSecondaryTeamRoles.mutate({ userId: member.id, teamRoles: [...member.secondaryTeamRoles, role] })
    }
  }

  const summaryText =
    member.teamRole === null && member.secondaryTeamRoles.length === 0
      ? '+ role'
      : [
          member.teamRole ? teamRoleLabels[member.teamRole] : null,
          ...member.secondaryTeamRoles.map((role) => teamRoleLabels[role]),
        ]
          .filter(Boolean)
          .join(', ')

  return (
    <>
      <Button
        variant="secondary"
        className="mt-auto max-w-full self-start"
        aria-label={`Role: ${member.inGameNickname ?? member.displayName}`}
        onClick={() => setIsOpen(true)}
      >
        <span className="truncate">{summaryText}</span>
      </Button>

      {isOpen && (
        <Modal
          title={`Role: ${member.inGameNickname ?? member.displayName}`}
          onClose={() => setIsOpen(false)}
        >
          <p className="text-sm text-text-muted">Zaznacz role, gwiazdką ustaw główną.</p>
          {teamRoles.map((role) => {
            const isActive = role === member.teamRole || member.secondaryTeamRoles.includes(role)
            const isPrimary = role === member.teamRole

            return (
              <div key={role} className="flex items-center gap-2">
                <Checkbox
                  className="flex-1"
                  label={teamRoleLabels[role]}
                  checked={isActive}
                  disabled={isPending}
                  onChange={(event) => toggleActive(role, event.target.checked)}
                />
                <button
                  type="button"
                  aria-label={`${teamRoleLabels[role]}: ${isPrimary ? 'rola główna' : 'ustaw jako główną'}`}
                  aria-pressed={isPrimary}
                  disabled={isPending}
                  onClick={() => setPrimary(role)}
                  className={`flex h-11 w-11 items-center justify-center disabled:opacity-40 ${
                    isPrimary ? 'text-primary-400' : 'text-text-muted'
                  }`}
                >
                  <Icon name="star" className={`h-5 w-5 ${isPrimary ? 'fill-current' : ''}`} />
                </button>
              </div>
            )
          })}
        </Modal>
      )}
    </>
  )
}
