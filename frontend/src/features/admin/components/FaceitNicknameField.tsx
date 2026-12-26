import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import type { TeamMember } from '../../../services/rosterApi'
import { useFindFaceitNickname, useSetFaceitNickname } from '../../roster/hooks/useRoster'
import { parseFaceitNickname } from '../faceitNickname'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

/** Longest FACEIT nickname the backend accepts. */
const faceitNicknameMaxLength = 64

/** Manual FACEIT nickname input (fallback when the SteamID64 isn't linked on FACEIT) with an explicit save; empty clears it. */
export function FaceitNicknameField({ member }: { member: TeamMember }) {
  const setNickname = useSetFaceitNickname()
  const lookup = useFindFaceitNickname()
  const [draft, setDraft] = useState<string | null>(null)
  const saved = member.faceitNickname ?? ''
  const value = draft ?? saved
  const trimmed = parseFaceitNickname(value)
  const isDirty = trimmed !== saved
  useUnsavedWork(draft !== null && isDirty)
  const isValid = trimmed.length <= faceitNicknameMaxLength && (value === '' || trimmed !== '')

  function save() {
    setNickname.mutate(
      { userId: member.id, nickname: trimmed === '' ? null : trimmed },
      { onSuccess: () => setDraft(null) },
    )
  }

  // Only proposes: the Manager still has to press Save.
  function find() {
    setNickname.reset()
    lookup.mutate(member.id, { onSuccess: ({ nickname }) => setDraft(nickname) })
  }

  const invalidReason =
    trimmed.length > faceitNicknameMaxLength
      ? `Nick może mieć najwyżej ${faceitNicknameMaxLength} znaki`
      : 'Nick nie może być pusty'
  const error = !isValid ? invalidReason : (lookup.error?.message ?? setNickname.error?.message)

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <Field
        label="Nick FACEIT"
        hint={
          lookup.data && isDirty
            ? 'Znaleziono na FACEIT: sprawdź nick i kliknij „Zapisz nick”.'
            : 'Potrzebny tylko, gdy gracza nie da się znaleźć po SteamID. Możesz wkleić link do profilu.'
        }
        error={error}
      >
        {(control) => (
          <Input
            {...control}
            value={value}
            autoComplete="off"
            onChange={(event) => {
              setNickname.reset()
              setDraft(event.target.value)
            }}
          />
        )}
      </Field>
      <div className="flex flex-wrap items-center gap-3">
        <Button variant="secondary" disabled={!isDirty || !isValid || setNickname.isPending} onClick={save}>
          Zapisz nick
        </Button>
        {member.steamId64 && !saved && (
          <Button variant="ghost" disabled={lookup.isPending} onClick={find}>
            Znajdź po Steam
          </Button>
        )}
        {setNickname.isSuccess && <span className="text-xs text-success-400">Zapisano</span>}
      </div>
    </div>
  )
}
