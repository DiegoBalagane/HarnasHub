import { memo, useCallback, useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import type { AccessLevel, RosterSlot, TeamMember } from '../../../services/rosterApi'
import {
  useSetFaceitNickname,
  useSetIsCoach,
  useSetVisibility,
  useUpdateRole,
  useUpdateRosterSlot,
  useUpdateSteamId64,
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
import { isValidSteamId64 } from '../steamId'

/** Grid template shared by the table header and every row so columns stay aligned. */
export const userGridColumns =
  'grid-cols-[minmax(160px,1fr)_130px_90px_140px_80px_80px_minmax(240px,300px)_minmax(200px,260px)_90px]'

/** Longest FACEIT nickname the backend accepts. */
const faceitNicknameMaxLength = 64

const selectClass =
  'w-full rounded-md border border-surface-border bg-surface-card px-2 py-1 text-sm outline-none focus:border-control-border'

interface UserRowProps {
  member: TeamMember
  isSelf: boolean
  onDelete: (member: TeamMember) => void
}

/** One account in the admin table: access level, Coach tag, roster slot, visibility toggles (saved at once), SteamID64 and FACEIT nickname (explicit save) and delete. */
export const UserRow = memo(function UserRow({ member, isSelf, onDelete }: UserRowProps) {
  const updateRole = useUpdateRole()
  const setIsCoach = useSetIsCoach()
  const updateSlot = useUpdateRosterSlot()
  const errors = [updateRole, setIsCoach, updateSlot].filter((m) => m.isError).map((m) => m.error?.message)
  const primaryName = member.inGameNickname ?? member.displayName
  const showsDiscordName = member.inGameNickname !== null && member.inGameNickname !== member.displayName

  return (
    <li className="px-4 py-3">
      <div className={`grid items-center ${userGridColumns} gap-x-3 gap-y-1`}>
        <span className="flex min-w-0 items-center gap-2">
          {member.avatarUrl && (
            <img src={member.avatarUrl} alt="" className="h-6 w-6 shrink-0 rounded-full" />
          )}
          <span className="flex min-w-0 flex-col">
            <span className="truncate font-medium" title={primaryName}>
              {primaryName}
            </span>
            {showsDiscordName && (
              <span className="truncate text-xs text-text-subtle" title="Nazwa z Discorda">
                {member.displayName}
              </span>
            )}
          </span>
        </span>

        {isSelf ? (
          <span title={accessLevelDescriptions[member.role]} className="text-sm text-text-muted">
            {accessLevelLabels[member.role]}
          </span>
        ) : (
          <select
            value={member.role}
            disabled={updateRole.isPending}
            aria-label={`Uprawnienia: ${primaryName}`}
            title={accessLevelDescriptions[member.role]}
            onChange={(event) =>
              updateRole.mutate({ userId: member.id, role: event.target.value as AccessLevel })
            }
            className={selectClass}
          >
            {accessLevels.map((level) => (
              <option key={level} value={level}>
                {accessLevelLabels[level]}
              </option>
            ))}
          </select>
        )}

        <label
          title={member.role === 'Guest' ? 'Najpierw nadaj poziom uprawnień' : isCoachDescription}
          className="flex items-center gap-1 text-xs text-text-muted"
        >
          <input
            type="checkbox"
            checked={member.isCoach}
            disabled={setIsCoach.isPending || member.role === 'Guest'}
            aria-label={`${isCoachLabel}: ${primaryName}`}
            onChange={(event) => setIsCoach.mutate({ userId: member.id, isCoach: event.target.checked })}
          />
          {isCoachLabel}
        </label>

        <select
          value={member.rosterSlot ?? ''}
          disabled={updateSlot.isPending}
          aria-label={`Status w składzie: ${primaryName}`}
          onChange={(event) =>
            updateSlot.mutate({
              userId: member.id,
              rosterSlot: event.target.value === '' ? null : (event.target.value as RosterSlot),
            })
          }
          className={selectClass}
        >
          <option value="">Nieprzypisany</option>
          {rosterSlots.map((slot) => (
            <option key={slot} value={slot}>
              {rosterSlotLabels[slot]}
            </option>
          ))}
        </select>

        <VisibilityCheckbox member={member} field="showInStats" label="Statystyki" />
        <VisibilityCheckbox member={member} field="showInCalendar" label="Kalendarz" />

        <SteamIdField member={member} />
        <FaceitNicknameField member={member} />

        <div className="flex justify-end">
          {!isSelf && (
            <button
              type="button"
              onClick={() => onDelete(member)}
              className="shrink-0 rounded-md border border-surface-border px-2 py-1 text-xs text-text-muted transition hover:border-danger-500 hover:text-danger-400"
            >
              Usuń konto
            </button>
          )}
        </div>
      </div>
      {errors.map((message) => (
        <p key={message} className="pt-1 text-xs text-danger-400">
          {message}
        </p>
      ))}
    </li>
  )
})

/** Manager's fallback SteamID64 input: says where the value came from and asks before replacing one Steam confirmed. */
function SteamIdField({ member }: { member: TeamMember }) {
  const updateSteamId64 = useUpdateSteamId64()
  const [draft, setDraft] = useState<string | null>(null)
  const value = draft ?? member.steamId64 ?? ''
  const isValid = isValidSteamId64(value)
  const isDirty = value.trim() !== (member.steamId64 ?? '')
  const [isConfirming, setConfirming] = useState(false)
  const [wasTheirs, setWasTheirs] = useState(false)
  const cancelConfirm = useCallback(() => setConfirming(false), [])
  const name = member.inGameNickname ?? member.displayName

  function save() {
    setConfirming(false)
    const trimmed = value.trim()
    updateSteamId64.mutate(
      { userId: member.id, steamId64: trimmed === '' ? null : trimmed, previousBelongedToMember: wasTheirs },
      { onSuccess: () => setDraft(null) },
    )
  }

  return (
    <div className="flex min-w-0 flex-col gap-0.5">
      <div className="flex items-center gap-2">
        <input
          inputMode="numeric"
          maxLength={17}
          placeholder="76561198012345678"
          value={value}
          aria-label={`SteamID64: ${name}`}
          aria-invalid={!isValid}
          onChange={(event) => {
            updateSteamId64.reset()
            setDraft(event.target.value.replace(/[^0-9]/g, ''))
          }}
          className={`min-w-0 flex-1 rounded-md border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border ${
            isValid ? 'border-surface-border' : 'border-danger-500'
          }`}
        />
        <Button
          size="sm"
          disabled={!isDirty || !isValid || updateSteamId64.isPending}
          onClick={() => {
            setWasTheirs(false)
            if (member.steamId64) setConfirming(true)
            else save()
          }}
        >
          Zapisz
        </Button>
      </div>
      {member.steamId64 && (
        <span className={`text-xs ${member.steamLinkedAtUtc ? 'text-success-400' : 'text-text-subtle'}`}>
          {member.steamLinkedAtUtc ? 'Potwierdzone przez Steam' : 'Wpis ręczny'}
        </span>
      )}
      {!isValid && <span className="text-xs text-danger-400">To nie wygląda na prawidłowy SteamID64</span>}
      {updateSteamId64.isError && (
        <span className="text-xs text-danger-400">{updateSteamId64.error.message}</span>
      )}
      {updateSteamId64.isSuccess && <span className="text-xs text-success-400">Zapisano</span>}
      {isConfirming && (
        <ConfirmDialog
          title={member.steamLinkedAtUtc ? 'Nadpisać potwierdzone konto Steam?' : 'Zmienić wpisany numer?'}
          message={
            member.steamLinkedAtUtc ? (
              `${name} ma konto potwierdzone przez Steam. Zmiana zdejmie to potwierdzenie.`
            ) : (
              <label className="flex items-start gap-2">
                <input
                  type="checkbox"
                  checked={wasTheirs}
                  onChange={(event) => setWasTheirs(event.target.checked)}
                />
                <span>
                  Poprzedni numer należał do tej osoby (nie był pomyłką). Jej statystyki spod niego zostaną
                  usunięte razem z kontem.
                </span>
              </label>
            )
          }
          confirmLabel={value.trim() === '' ? 'Wyczyść' : 'Nadpisz'}
          onConfirm={save}
          onCancel={cancelConfirm}
        />
      )}
    </div>
  )
}

/** Visibility switch that saves at once; shows the value being saved while the request is pending and an error if it fails. */
function VisibilityCheckbox({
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
  const name = member.inGameNickname ?? member.displayName

  return (
    <label
      title={
        checked
          ? `${label}: widoczny — odznacz, aby ukryć (dane zostają)`
          : `${label}: ukryty — zaznacz, aby pokazać`
      }
      className="flex flex-col gap-0.5 text-xs text-text-muted"
    >
      <span className="flex items-center gap-1">
        <input
          type="checkbox"
          checked={checked}
          disabled={setVisibility.isPending}
          aria-label={`${label}: ${name}`}
          onChange={(event) =>
            setVisibility.mutate({
              userId: member.id,
              showInStats: field === 'showInStats' ? event.target.checked : member.showInStats,
              showInCalendar: field === 'showInCalendar' ? event.target.checked : member.showInCalendar,
            })
          }
        />
        {checked ? 'Tak' : 'Ukryty'}
      </span>
      {setVisibility.isError && <span className="text-danger-400">{setVisibility.error.message}</span>}
    </label>
  )
}

/** Manual FACEIT nickname input (fallback when the SteamID64 isn't linked on FACEIT) with an explicit per-row save; empty clears it. */
function FaceitNicknameField({ member }: { member: TeamMember }) {
  const setNickname = useSetFaceitNickname()
  const [draft, setDraft] = useState<string | null>(null)
  const saved = member.faceitNickname ?? ''
  const value = draft ?? saved
  const trimmed = value.trim()
  const isDirty = trimmed !== saved
  const isValid = trimmed.length <= faceitNicknameMaxLength && (value === '' || trimmed !== '')

  function save() {
    setNickname.mutate(
      { userId: member.id, nickname: trimmed === '' ? null : trimmed },
      { onSuccess: () => setDraft(null) },
    )
  }

  return (
    <div className="flex min-w-0 flex-col gap-0.5">
      <div className="flex items-center gap-2">
        <input
          maxLength={faceitNicknameMaxLength}
          placeholder="Nick FACEIT"
          value={value}
          aria-label={`Nick FACEIT: ${member.inGameNickname ?? member.displayName}`}
          aria-invalid={!isValid}
          onChange={(event) => {
            setNickname.reset()
            setDraft(event.target.value)
          }}
          className={`min-w-0 flex-1 rounded-md border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border ${
            isValid ? 'border-surface-border' : 'border-danger-500'
          }`}
        />
        <Button size="sm" disabled={!isDirty || !isValid || setNickname.isPending} onClick={save}>
          Zapisz
        </Button>
      </div>
      {!isValid && <span className="text-xs text-danger-400">Nick nie może być pusty</span>}
      {setNickname.isError && <span className="text-xs text-danger-400">{setNickname.error.message}</span>}
      {setNickname.isSuccess && <span className="text-xs text-success-400">Zapisano</span>}
    </div>
  )
}
