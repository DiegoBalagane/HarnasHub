import { memo, useState } from 'react'
import type { Job } from '../../../services/jobsApi'
import type {
  AnalyzeDemoResult,
  FaceitFactionPrefill,
  FaceitMatchPrefill,
} from '../../../services/resultsApi'
import { Button } from '../../../components/ui/Button'
import { JobProgress } from '../../jobs/components/JobProgress'
import { DemoTeamPicker } from './DemoTeamPicker'
import { FaceitMatchLinkField } from './FaceitMatchLinkField'

/** Props of {@link DemoAnalysisSection}. */
interface DemoAnalysisSectionProps {
  /** Changing it remounts the file input (the only way to clear a chosen file). */
  inputKey: number
  onFileSelected: (file: File) => void
  /** Stops the upload or analysis in progress. */
  onCancel: () => void
  /** Runs the failed demo again; absent when there is nothing to retry. */
  onRetry?: () => void
  job?: Pick<Job, 'status' | 'progress' | 'stage'>
  isStarting: boolean
  uploadPercent: number | null
  error: string | null
  analysis: AnalyzeDemoResult | null
  selectedTeam: 'A' | 'B' | ''
  onPickTeam: (team: 'A' | 'B') => void
  onFaceitMatch: (match: FaceitMatchPrefill) => void
  /** The opponent's FACEIT faction when the file name identified a FACEIT match and the opponent side is known. */
  opponentFaction: FaceitFactionPrefill | null
  linkOpponent: boolean
  onLinkOpponentChange: (value: boolean) => void
}

/** Demo step of the result form: file picker, background analysis progress, team pick and the FACEIT match recognised
 * from the file name (with the "link the opponent" option). */
export const DemoAnalysisSection = memo(function DemoAnalysisSection({
  inputKey,
  onFileSelected,
  onCancel,
  onRetry,
  job,
  isStarting,
  uploadPercent,
  error,
  analysis,
  selectedTeam,
  onPickTeam,
  onFaceitMatch,
  opponentFaction,
  linkOpponent,
  onLinkOpponentChange,
}: DemoAnalysisSectionProps) {
  const faceit = analysis?.faceitMatch ?? null
  const [isDragging, setIsDragging] = useState(false)
  const isBusy = isStarting || job?.status === 'Queued' || job?.status === 'Running'

  return (
    <>
      <label
        onDragOver={(event) => {
          event.preventDefault()
          setIsDragging(true)
        }}
        onDragLeave={() => setIsDragging(false)}
        onDrop={(event) => {
          event.preventDefault()
          setIsDragging(false)
          const file = event.dataTransfer.files[0]
          if (file) onFileSelected(file)
        }}
        className={`flex min-w-0 cursor-pointer flex-col items-center gap-1 rounded-xl border border-dashed px-4 py-5 text-center transition-colors focus-within:outline-2 focus-within:outline-primary-500 ${
          isDragging
            ? 'border-primary-500 bg-surface-raised'
            : 'border-control-border hover:bg-surface-raised'
        }`}
      >
        <span className="text-base font-medium text-text">Wgraj demkę</span>
        <span className="text-sm text-text-muted">
          Upuść plik .dem albo wybierz. Wypełni mapę, wynik i statystyki; nazwa z FACEIT także rywala i datę.
        </span>
        <input
          type="file"
          accept=".dem"
          aria-label="Plik demki"
          key={inputKey}
          onChange={(event) => {
            const file = event.target.files?.[0]
            if (file) onFileSelected(file)
          }}
          className="mt-2 w-full min-w-0 text-sm text-text-muted file:mr-3 file:min-h-11 file:rounded-lg file:border-0 file:bg-surface-raised file:px-4 file:text-sm file:text-text"
        />
      </label>

      <JobProgress
        job={job}
        isStarting={isStarting}
        uploadPercent={uploadPercent}
        startingLabel="Wgrywanie demki…"
        error={error}
      />
      {error && onRetry && (
        <Button variant="secondary" size="sm" className="self-start" onClick={onRetry}>
          Spróbuj ponownie
        </Button>
      )}
      {isBusy && !error && (
        <Button variant="secondary" size="sm" className="self-start" onClick={onCancel}>
          {isStarting ? 'Przerwij wgrywanie' : 'Porzuć analizę'}
        </Button>
      )}

      {analysis && (
        <div className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-raised p-3 text-sm">
          <p className="text-text-muted">
            Rund w demce: {analysis.roundsPlayed}
            {analysis.mapName ? ` · Mapa: ${analysis.mapName}` : ''} — która drużyna to my?
          </p>
          <DemoTeamPicker analysis={analysis} selectedTeam={selectedTeam} onPickTeam={onPickTeam} />
          <p className="text-xs text-text-subtle">
            Wybór wypełnia pola wyniku niżej — możesz je jeszcze poprawić ręcznie przed zapisem.
          </p>

          {faceit && (
            <p className="text-xs text-text-muted">
              Rozpoznano mecz FACEIT{faceit.competitionName ? ` (${faceit.competitionName})` : ''} —
              uzupełniono
              {opponentFaction ? ' rywala,' : ''} datę i kategorię. Wszystko możesz zmienić.
            </p>
          )}
          {faceit && opponentFaction && (
            <label className="flex min-h-11 items-center gap-3 text-sm text-text-muted">
              <input
                type="checkbox"
                className="h-5 w-5 shrink-0 accent-primary-500"
                checked={linkOpponent}
                onChange={(event) => onLinkOpponentChange(event.target.checked)}
              />
              Powiąż rywala z FACEIT ({opponentFaction.nicknames.join(', ')})
            </label>
          )}
          {!faceit && <FaceitMatchLinkField analysis={analysis} onFound={onFaceitMatch} />}
          {analysis.faceitNote && <p className="text-xs text-text-subtle">{analysis.faceitNote}</p>}
        </div>
      )}
    </>
  )
})
