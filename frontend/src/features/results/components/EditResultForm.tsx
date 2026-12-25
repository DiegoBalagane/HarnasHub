import { useState } from 'react'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Textarea } from '../../../components/ui/Input'
import { ApiError } from '../../../services/apiClient'
import type { MapName } from '../../../services/nadesApi'
import type { MatchResult } from '../../../services/resultsApi'
import { toDateTimeLocal } from '../faceitPrefill'
import { useUpdateResult } from '../hooks/useResults'
import { isDraftComplete, type ResultDraft } from '../resultDraft'
import { ResultFields } from './ResultFields'

interface EditResultFormProps {
  result: MatchResult
  onClose: () => void
}

/** Coach/Manager-only form for editing a logged result's metadata — never touches its imported player stat lines. */
export function EditResultForm({ result, onClose }: EditResultFormProps) {
  const [initial] = useState<ResultDraft>(() => ({
    opponent: result.opponent,
    ourScore: String(result.ourScore),
    opponentScore: String(result.opponentScore),
    mapName: (result.mapName as MapName) ?? '',
    playedAt: toDateTimeLocal(result.playedAtUtc),
    category: result.category,
    tournamentId: result.tournamentId ?? '',
    leagueId: result.leagueId ?? '',
  }))
  const [draft, setDraft] = useState(initial)
  const [demoUrl, setDemoUrl] = useState(result.demoUrl ?? '')
  const [notes, setNotes] = useState(result.notes ?? '')
  const updateResult = useUpdateResult()

  useModalGuard({
    isBusy: updateResult.isPending,
    isDirty: draft !== initial || demoUrl !== (result.demoUrl ?? '') || notes !== (result.notes ?? ''),
  })

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    updateResult.mutate(
      {
        matchResultId: result.id,
        payload: {
          opponent: draft.opponent,
          ourScore: Number(draft.ourScore),
          opponentScore: Number(draft.opponentScore),
          mapName: draft.mapName || null,
          demoUrl: demoUrl || null,
          notes: notes || null,
          playedAtUtc: new Date(draft.playedAt).toISOString(),
          category: draft.category,
          tournamentId: draft.category === 'Tournament' ? draft.tournamentId || null : null,
          leagueId: draft.category === 'League' ? draft.leagueId || null : null,
        },
      },
      { onSuccess: onClose },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full min-w-0 flex-col gap-4">
      <ResultFields draft={draft} onChange={(patch) => setDraft((current) => ({ ...current, ...patch }))} />

      <Field label="Link do demki (opcjonalnie)">
        {(control) => (
          <Input {...control} value={demoUrl} onChange={(event) => setDemoUrl(event.target.value)} />
        )}
      </Field>
      <Field label="Notatki pomeczowe (opcjonalnie)">
        {(control) => (
          <Textarea {...control} value={notes} onChange={(event) => setNotes(event.target.value)} />
        )}
      </Field>

      {updateResult.isError && (
        <p role="alert" className="text-sm text-danger-400">
          {updateResult.error instanceof ApiError
            ? updateResult.error.message
            : 'Nie udało się zapisać zmian.'}
        </p>
      )}

      <Button type="submit" isLoading={updateResult.isPending} disabled={!isDraftComplete(draft)}>
        Zapisz zmiany
      </Button>
    </form>
  )
}
