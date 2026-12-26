import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Textarea } from '../../../components/ui/Input'
import { ApiError } from '../../../services/apiClient'
import { splitDemoFiles } from '../../../services/demoFile'
import { RejectedFiles } from '../../../components/RejectedFiles'
import { useLinkOpponentFaceit } from '../../opponentReport/hooks/useOpponentReport'
import { linkSourceOf, toDateTimeLocal } from '../faceitPrefill'
import { useAddResult, useAnalyzeDemo, useResults } from '../hooks/useResults'
import { useResultDraft } from '../hooks/useResultDraft'
import { findSameResult, missingDraftFields } from '../resultDraft'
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
  const [rejected, setRejected] = useState<string[]>([])
  const addResult = useAddResult()
  const results = useResults()
  const analyzeDemo = useAnalyzeDemo()
  const form = useResultDraft(analyzeDemo.result)
  const { draft, analysis, faction, selectedTeam, notes, linkOpponent } = form
  const linkFaceit = useLinkOpponentFaceit(draft.opponent)

  // A job left running by a closed modal brings the fields back with it.
  const showFields = isManual || form.isDirty || analyzeDemo.isBusy || analyzeDemo.isSucceeded

  function handleDemoSelected(file: File) {
    const problems = splitDemoFiles([file]).rejected
    setRejected(problems)
    if (problems.length > 0) return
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
          navigate(`/results/${result.id}`, { state: { timelineWarning: result.timelineWarning } })
        },
      },
    )
  }

  const missing = missingDraftFields(draft)
  // A demo of an already logged game is recognised by the server; this covers matches that have no demo to compare.
  const sameResult = analysis?.duplicateOf ? undefined : findSameResult(results.data ?? [], draft)
  const needsConfirmation = !!analysis?.isIncomplete && !form.acceptIncomplete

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
        onRetry={analyzeDemo.retry}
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
      <RejectedFiles rejected={rejected} />

      {analysis?.timelineNote && (
        <p role="alert" className="rounded-xl bg-surface-raised p-3 text-sm text-warning-300">
          {analysis.timelineNote}
        </p>
      )}
      {analysis?.duplicateOf && (
        <p role="alert" className="rounded-xl bg-surface-raised p-3 text-sm text-warning-300">
          Ten mecz jest już zapisany ({analysis.duplicateOf.opponent},{' '}
          {new Date(analysis.duplicateOf.playedAtUtc).toLocaleDateString('pl-PL')}). Możesz zapisać go drugi
          raz, ale statystyki policzą się podwójnie.{' '}
          <Link className="underline" to={`/results/${analysis.duplicateOf.matchResultId}`}>
            Otwórz zapisany mecz
          </Link>
        </p>
      )}
      {analysis?.isIncomplete && (
        <div className="flex flex-col gap-1 rounded-xl bg-surface-raised p-3 text-sm">
          <p role="alert" className="text-warning-300">
            Ta demka urywa się przed końcem meczu (rund: {analysis.roundsPlayed}), więc wynik i statystyki są
            niepełne. Najlepiej pobierz plik jeszcze raz.
          </p>
          <label className="flex min-h-11 items-center gap-3 text-text-muted">
            <input
              type="checkbox"
              className="h-5 w-5 shrink-0 accent-primary-500"
              checked={form.acceptIncomplete}
              onChange={(event) => form.setAcceptIncomplete(event.target.checked)}
            />
            Zapisz mimo to
          </label>
        </div>
      )}

      {!showFields && (
        <Button variant="secondary" onClick={() => setIsManual(true)}>
          Wpisz ręcznie
        </Button>
      )}

      {showFields && (
        <>
          <ResultFields draft={draft} onChange={form.change} isDateGuessed={form.isDateGuessed} />

          {sameResult && !addResult.isPending && (
            <p role="alert" className="rounded-xl bg-surface-raised p-3 text-sm text-warning-300">
              Taki wynik jest już zapisany tego dnia (ten sam rywal, mapa i wynik). Jeśli to inny mecz, zapisz
              mimo to.{' '}
              <Link className="underline" to={`/results/${sameResult.id}`}>
                Otwórz zapisany mecz
              </Link>
            </p>
          )}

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
            disabled={analyzeDemo.isBusy || missing.length > 0 || needsConfirmation}
          >
            Zapisz wynik
          </Button>
          {missing.length > 0 && (
            <p className="text-xs text-text-muted">Żeby zapisać, uzupełnij: {missing.join(', ')}.</p>
          )}
          {needsConfirmation && (
            <p className="text-xs text-text-muted">Żeby zapisać, potwierdź niepełną demkę powyżej.</p>
          )}
        </>
      )}
    </form>
  )
}
