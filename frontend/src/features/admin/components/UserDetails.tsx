import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Select } from '../../../components/ui/Input'
import { Checkbox, Switch } from '../../../components/ui/Toggle'
import type { AccessLevel, RosterSlot, TeamMember } from '../../../services/rosterApi'
import {
  useSetIsCoach,
  useSetVisibility,
  useUpdateRole,
  useUpdateRosterSlot,
} from '../../roster/hooks/useRoster'
import {
  accessLevelDescriptions,
  accessLevelLabels,
  accessLevels,
  isCoachDescription,
  isCoachLabel,
  rosterSlotLabels,
  rosterSlots,
} from '../../roster/labels'
import { FaceitNicknameField } from './FaceitNicknameField'
import { SteamIdField } from './SteamIdField'

interface UserDetailsProps {
  member: TeamMember
  isSelf: boolean
  onDelete: (member: TeamMember) => void
}

/** Everything a Manager can set on one account: access level, Coach tag, roster slot, visibility (saved at once), SteamID64 and FACEIT nickname (explicit save) and delete. */
export function UserDetails({ member, isSelf, onDelete }: UserDetailsProps) {
  const updateRole = useUpdateRole()
  const setIsCoach = useSetIsCoach()
  const updateSlot = useUpdateRosterSlot()
  const errors = [updateRole, setIsCoach, updateSlot].filter((m) => m.isError).map((m) => m.error?.message)
  const name = member.inGameNickname ?? member.displayName

  return (
    <div className="flex flex-col gap-4">
      {name !== member.displayName && (
        <p className="text-sm break-words text-text-muted">Na Discordzie: {member.displayName}</p>
      )}

      {isSelf ? (
        <p className="text-sm text-text-muted">
          Uprawnienia: {accessLevelLabels[member.role]} — własnych nie można zmienić.
        </p>
      ) : (
        <Field label="Uprawnienia" hint={accessLevelDescriptions[member.role]}>
          {(control) => (
            <Select
              {...control}
              value={member.role}
              disabled={updateRole.isPending}
              onChange={(event) =>
                updateRole.mutate({ userId: member.id, role: event.target.value as AccessLevel })
              }
            >
              {accessLevels.map((level) => (
                <option key={level} value={level}>
                  {accessLevelLabels[level]}
                </option>
              ))}
            </Select>
          )}
        </Field>
      )}

      <Field label="Status w składzie">
        {(control) => (
          <Select
            {...control}
            value={member.rosterSlot ?? ''}
            disabled={updateSlot.isPending}
            onChange={(event) =>
              updateSlot.mutate({
                userId: member.id,
                rosterSlot: event.target.value === '' ? null : (event.target.value as RosterSlot),
              })
            }
          >
            <option value="">Nieprzypisany</option>
            {rosterSlots.map((slot) => (
              <option key={slot} value={slot}>
                {rosterSlotLabels[slot]}
              </option>
            ))}
          </Select>
        )}
      </Field>

      <div>
        <Checkbox
          label={isCoachLabel}
          checked={member.isCoach && member.role !== 'Guest'}
          disabled={setIsCoach.isPending || member.role === 'Guest'}
          onChange={(event) => setIsCoach.mutate({ userId: member.id, isCoach: event.target.checked })}
        />
        <p className="text-xs text-text-muted">
          {member.role === 'Guest' ? 'Najpierw nadaj poziom uprawnień.' : isCoachDescription}
        </p>
      </div>

      <div>
        <VisibilitySwitch member={member} field="showInStats" label="Widoczny w statystykach" />
        <VisibilitySwitch member={member} field="showInCalendar" label="Widoczny w kalendarzu" />
        <p className="text-xs text-text-muted">
          Ukrycie usuwa gracza z rankingu i raportu rywala albo z kalendarza. Dane zostają, można to cofnąć.
        </p>
      </div>

      <SteamIdField member={member} />
      <FaceitNicknameField member={member} />

      {errors.map((message) => (
        <p key={message} role="alert" className="text-sm text-danger-400">
          {message}
        </p>
      ))}

      {!isSelf && (
        <Button variant="danger" className="self-start" onClick={() => onDelete(member)}>
          Usuń konto
        </Button>
      )}
    </div>
  )
}

/** Visibility switch that saves at once; shows the value being saved while the request is pending and an error if it fails. */
function VisibilitySwitch({
  member,
  field,
  label,
}: {
  member: TeamMember
  field: 'showInStats' | 'showInCalendar'
  label: string
}) {
  const setVisibility = useSetVisibility()
  const checked = (setVisibility.isPending ? setVisibility.variables?.[field] : undefined) ?? member[field]

  return (
    <>
      <Switch
        label={label}
        checked={checked}
        disabled={setVisibility.isPending}
        onChange={(event) =>
          setVisibility.mutate({
            userId: member.id,
            showInStats: field === 'showInStats' ? event.target.checked : member.showInStats,
            showInCalendar: field === 'showInCalendar' ? event.target.checked : member.showInCalendar,
          })
        }
      />
      {setVisibility.isError && <p className="text-xs text-danger-400">{setVisibility.error.message}</p>}
    </>
  )
}
