import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { TeamMember } from '../../../services/rosterApi'
import { useFindFaceitNickname, useSetFaceitNickname } from '../../roster/hooks/useRoster'

/** Longest FACEIT nickname the backend accepts. */
const faceitNicknameMaxLength = 64

/** Manual FACEIT nickname input (fallback when the SteamID64 isn't linked on FACEIT) with an explicit per-row save; empty clears it. */
export function FaceitNicknameField({ member }: { member: TeamMember }) {
  const setNickname = useSetFaceitNickname()
  const lookup = useFindFaceitNickname()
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

  // Only proposes: the Manager still has to press Save.
  function find() {
    setNickname.reset()
    lookup.mutate(member.id, { onSuccess: ({ nickname }) => setDraft(nickname) })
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
        {member.steamId64 && !saved && (
          <Button size="sm" variant="ghost" disabled={lookup.isPending} onClick={find}>
            Znajdź po Steam
          </Button>
        )}
      </div>
      {lookup.isError && <span className="text-xs text-danger-400">{lookup.error.message}</span>}
      {lookup.data && isDirty && (
        <span className="text-xs text-text-muted">
          Znaleziono na FACEIT: sprawdź nick i kliknij „Zapisz”.
        </span>
      )}
      {!isValid && <span className="text-xs text-danger-400">Nick nie może być pusty</span>}
      {setNickname.isError && <span className="text-xs text-danger-400">{setNickname.error.message}</span>}
      {setNickname.isSuccess && <span className="text-xs text-success-400">Zapisano</span>}
    </div>
  )
}
