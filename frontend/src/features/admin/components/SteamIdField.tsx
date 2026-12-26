import { useCallback, useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { Checkbox } from '../../../components/ui/Toggle'
import type { TeamMember } from '../../../services/rosterApi'
import { useUpdateSteamId64 } from '../../roster/hooks/useRoster'
import { isValidSteamId64, readSteamIdInput } from '../steamId'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

/** Manager's fallback SteamID64 input (a number or a profile link): says where the value came from and asks before replacing it. */
export function SteamIdField({ member }: { member: TeamMember }) {
  const updateSteamId64 = useUpdateSteamId64()
  const [draft, setDraft] = useState<string | null>(null)
  const [isConfirming, setConfirming] = useState(false)
  const [wasTheirs, setWasTheirs] = useState(false)
  const cancelConfirm = useCallback(() => setConfirming(false), [])

  const { value, isVanityLink } = readSteamIdInput(draft ?? member.steamId64 ?? '')
  const isValid = isValidSteamId64(value)
  const isDirty = value.trim() !== (member.steamId64 ?? '')
  useUnsavedWork(draft !== null && isDirty)
  const name = member.inGameNickname ?? member.displayName
  const error = isVanityLink
    ? 'Link /id/… nie zawiera numeru. Wklej link steamcommunity.com/profiles/… albo poproś gracza o „Połącz ze Steam”.'
    : !isValid
      ? 'To nie wygląda na prawidłowy SteamID64'
      : updateSteamId64.error?.message

  function save() {
    setConfirming(false)
    const trimmed = value.trim()
    updateSteamId64.mutate(
      { userId: member.id, steamId64: trimmed === '' ? null : trimmed, previousBelongedToMember: wasTheirs },
      { onSuccess: () => setDraft(null) },
    )
  }

  const source = member.steamId64 && (member.steamLinkedAtUtc ? 'Potwierdzone przez Steam' : 'Wpis ręczny')

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <Field label="SteamID64 lub link do profilu" hint={source} error={error}>
        {(control) => (
          <Input
            {...control}
            value={value}
            placeholder="76561198012345678"
            autoComplete="off"
            onChange={(event) => {
              updateSteamId64.reset()
              setDraft(event.target.value)
            }}
          />
        )}
      </Field>
      <div className="flex flex-wrap items-center gap-3">
        <Button
          variant="secondary"
          disabled={!isDirty || !isValid || updateSteamId64.isPending}
          onClick={() => {
            setWasTheirs(false)
            if (member.steamId64) setConfirming(true)
            else save()
          }}
        >
          Zapisz SteamID
        </Button>
        {updateSteamId64.isSuccess && <span className="text-xs text-success-400">Zapisano</span>}
      </div>
      {isConfirming && (
        <ConfirmDialog
          title={member.steamLinkedAtUtc ? 'Nadpisać potwierdzone konto Steam?' : 'Zmienić wpisany numer?'}
          message={
            member.steamLinkedAtUtc ? (
              `${name} ma konto potwierdzone przez Steam. Zmiana zdejmie to potwierdzenie.`
            ) : (
              <Checkbox
                checked={wasTheirs}
                onChange={(event) => setWasTheirs(event.target.checked)}
                label="Poprzedni numer należał do tej osoby (nie był pomyłką). Jej statystyki spod niego zostaną usunięte razem z kontem."
              />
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
