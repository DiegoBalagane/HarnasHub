import { Select } from '../../../../components/ui/Input'
import { useRoster } from '../../../roster/hooks/useRoster'
import { teamRoleLabels } from '../../../roster/labels'
import { assigneeValue, parseAssignee, type PointAssignee } from '../../assignee'

interface AssigneeSelectProps {
  label: string
  value: PointAssignee
  onChange: (assignee: Required<PointAssignee>) => void
}

/** One player, one role or nobody in particular. */
export function AssigneeSelect({ label, value, onChange }: AssigneeSelectProps) {
  const { data: roster } = useRoster()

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
        {roster
          ?.filter((member) => member.role !== 'Guest')
          .map((member) => (
            <option key={member.id} value={`user:${member.id}`}>
              {member.inGameNickname ?? member.displayName}
            </option>
          ))}
      </optgroup>
    </Select>
  )
}
