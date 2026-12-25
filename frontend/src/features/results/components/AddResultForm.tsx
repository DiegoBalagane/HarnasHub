import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Textarea } from '../../../components/ui/Input'
import { ApiError } from '../../../services/apiClient'
import { useLinkOpponentFaceit } from '../../opponentReport/hooks/useOpponentReport'
import { linkSourceOf, toDateTimeLocal } from '../faceitPrefill'
import { useAddResult, useAnalyzeDemo } from '../hooks/useResults'
import { useResultDraft } from '../hooks/useResultDraft'
import { missingDraftFields } from '../resultDraft'
import { DemoAnalysisSection } from './DemoAnalysisSection'
import { ResultFields } from './ResultFields'

interface AddResultFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
}

/** Coach/Manager-only form for logging a result. Step one is a demo upload (a background job that prefills map, score,
 * stat lines and, for a FACEIT demo, the opponent, date and category) or typing by hand; every prefilled field stays
 * editable, so what is in the form at submit time is exactly what gets saved. */
export function AddResultForm({ onDone }: AddResultFormProps) {
  const [isManual, setIsManual] = useState(false)
  const navigate = useNavigate()
  // A file input keeps showing the chosen file name after its state is cleared — remounting it is the only way to reset it.
  const [demoInputKey, setDemoInputKey] = useState(0)
  const addResult = useAddResult()
  const analyzeDemo = useAnalyzeDemo()
  const form = useResultDraft(analyzeDemo.result)
  const { draft, analysis, faction, selectedTeam, notes, linkOpponent } = form
  const linkFaceit = useLinkOpponentFaceit(draft.opponent)

  // A job left running by a closed modal brings the fields back with it.
  const showFields = isManual || form.isDirty || analyzeDemo.isBusy || analyzeDemo.isSucceeded

  function handleDemoSelected(file: File) {
    form.clearAnalysis()
    if (file.lastModified) form.suggestPlayedAt(toDateTimeLocal(new Date(file.lastModified).toISOString()))
    analyzeDemo.start(file)
  }

  function handleCancelAnalysis() {
    analyzeDemo.cancel()
    setDemoInputKey((key) => key + 1)
  }

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const linkSource = linkOpponent && faction ? linkSourceOf(faction) : null
    const team = selectedTeam && analysis ? (selectedTeam === 'A' ? analysis.teamA : analysis.teamB) : null
    addResult.mutate(
      {
        opponent: draft.opponent,
        ourScore: draft.ourScore === '' ? undefined : Number(draft.ourScore),
        opponentScore: draft.opponentScore === '' ? undefined : Number(draft.opponentScore),
        mapName: draft.mapName || undefined,
        notes: notes || undefined,
        playedAtUtc: new Date(draft.playedAt || Date.now()).toISOString(),
        category: draft.category,
        tournamentId: draft.category === 'Tournament' ? draft.tournamentId || undefined : undefined,
        leagueId: draft.category === 'League' ? draft.leagueId || undefined : undefined,
        demoRoundsPlayed: analysis?.roundsPlayed,
        demoPlayers: analysis?.players,
        ourTeamSteamIds: team?.steamIds,
        pendingTimelineKey: analysis?.pendingTimelineKey ?? undefined,
      },
      {
        onSuccess: (result) => {
          // Runs as a background job (link + first FACEIT sync); its progress shows on the opponent's report page.
          if (linkSource) linkFaceit.start(linkSource)
          form.reset()
          setIsManual(false)
          setDemoInputKey((key) => key + 1)
          analyzeDemo.reset()
          onDone?.()
          navigate(`/results/${result.id}`)
        },
      },
    )
  }

  const missing = missingDraftFields(draft)

  useModalGuard({
    isBusy: analyzeDemo.isBusy || addResult.isPending,
    isDirty: form.isDirty,
    onDiscard: analyzeDemo.reset,
  })

  return (
    <form onSubmit={handleSubmit} className="flex w-full min-w-0 flex-col gap-4">
      <DemoAnalysisSection
        inputKey={demoInputKey}
        onFileSelected={handleDemoSelected}
        onCancel={handleCancelAnalysis}
        job={analyzeDemo.job}
        isStarting={analyzeDemo.isStarting}
        uploadPercent={analyzeDemo.uploadPercent}
        error={analyzeDemo.error}
        analysis={analysis}
        selectedTeam={selectedTeam}
        onPickTeam={form.pickTeam}
        onFaceitMatch={form.applyFaceitMatch}
        opponentFaction={faction}
        linkOpponent={linkOpponent}
        onLinkOpponentChange={form.setLinkOpponent}
      />

      {!showFields && (
        <Button variant="secondary" onClick={() => setIsManual(true)}>
          Wpisz ręcznie
        </Button>
      )}

      {showFields && (
        <>
          <ResultFields draft={draft} onChange={form.change} />

          <Field label="Notatki pomeczowe (opcjonalnie)">
            {(control) => (
              <Textarea {...control} value={notes} onChange={(event) => form.setNotes(event.target.value)} />
            )}
          </Field>

          {addResult.isError && (
            <p role="alert" className="text-sm text-danger-400">
              {addResult.error instanceof ApiError ? addResult.error.message : 'Nie udało się dodać wyniku.'}
            </p>
          )}

          <Button
            type="submit"
            isLoading={addResult.isPending}
            disabled={analyzeDemo.isBusy || missing.length > 0}
          >
            Zapisz wynik
          </Button>
          {missing.length > 0 && (
            <p className="text-xs text-text-muted">Żeby zapisać, uzupełnij: {missing.join(', ')}.</p>
          )}
        </>
      )}
    </form>
  )
}
