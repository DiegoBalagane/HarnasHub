import { Select } from '../../../../components/ui/Input'
import { useRoster } from '../../../roster/hooks/useRoster'
import { playsMatches, teamRoleLabels } from '../../../roster/labels'
import { assigneeValue, parseAssignee, type PointAssignee } from '../../assignee'

interface AssigneeSelectProps {
  label: string
  value: PointAssignee
  onChange: (assignee: Required<PointAssignee>) => void
}

/** One player, one role or nobody in particular. Only those who play are offered; someone assigned earlier who no
 * longer does stays selected and marked, until the editor picks somebody else. */
export function AssigneeSelect({ label, value, onChange }: AssigneeSelectProps) {
  const { data: roster } = useRoster()
  const players = roster?.filter(playsMatches) ?? []
  const { assignedUserId } = value
  const isOutsider = !!assignedUserId && !players.some((member) => member.id === assignedUserId)
  const outsider = isOutsider ? roster?.find((member) => member.id === assignedUserId) : undefined
  const outsiderName = outsider?.inGameNickname ?? outsider?.displayName ?? 'Przypisana osoba'

  return (
    <Select
      aria-label={label}
      value={assigneeValue(value)}
      onChange={(event) => onChange(parseAssignee(event.target.value))}
    >
      <option value="">Nikt konkretny</option>
      <optgroup label="Role">
        {Object.entries(teamRoleLabels).map(([role, roleLabel]) => (
          <option key={role} value={`role:${role}`}>
            {roleLabel}
          </option>
        ))}
      </optgroup>
      <optgroup label="Gracze">
        {players.map((member) => (
          <option key={member.id} value={`user:${member.id}`}>
            {member.inGameNickname ?? member.displayName}
          </option>
        ))}
        {isOutsider && (
          <option value={`user:${assignedUserId}`}>
            {roster ? `${outsiderName} (${outsider?.isCoach ? 'trener, ' : ''}nie gra)` : outsiderName}
          </option>
        )}
      </optgroup>
    </Select>
  )
}
