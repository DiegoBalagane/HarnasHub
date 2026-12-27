import { useCallback } from 'react'
import { EmptyState } from '../../../components/ui/EmptyState'
import { ErrorState } from '../../../components/ui/ErrorState'
import { BEST_PLAYS_SETTINGS } from '../../../constants'
import type { BestPlays, GenerateBestPlaysPayload } from '../../../services/bestPlaysApi'
import type { MapName } from '../../../services/nadesApi'
import { JobProgress } from '../../jobs/components/JobProgress'
import { plural } from '../../opponentReport/demoLabels'
import { useBestPlays } from '../hooks/useBestPlays'
import { DISCLAIMER } from '../labels'
import { GenerateForm } from './GenerateForm'
import { NadeResults } from './NadeResults'
import { TacticResults } from './TacticResults'

/** What the result was computed from. */
function ResultSummary({ plays }: { plays: BestPlays }) {
  const chance =
    plays.chanceSource === 'Model'
      ? `szansa na rundę z modelu${plays.modelVersion === null ? '' : ` (wersja ${plays.modelVersion})`}`
      : 'szansa na rundę z tabeli częstości'

  return (
    <div className="flex flex-col gap-1">
      <p className="text-sm font-medium">{DISCLAIMER}</p>
      <p className="text-sm text-text-muted">
        {plays.mapName} · {plays.side} · {plays.source === 'Pro' ? 'demki pro' : 'nasze mecze'} ·{' '}
        {plays.matches} {plural(plays.matches, 'mecz', 'mecze', 'meczów')}
        {plays.skippedMatches > 0 && ` (pominięte: ${plays.skippedMatches})`} · {chance}
      </p>
    </div>
  )
}

/** Playbook "Z demek" tab (Coach/Manager): generate the best grenades and tactics of the chosen map and save them. */
export function BestPlaysTab({ mapName }: { mapName: MapName }) {
  const { jobId, start, job, result, isStarting, isBusy, isExpired, error } = useBestPlays()
  const generate = useCallback(
    (options: Omit<GenerateBestPlaysPayload, 'mapName'>) => start({ mapName, ...options }),
    [mapName, start],
  )

  if ((BEST_PLAYS_SETTINGS.unverifiedRadarMaps as readonly string[]).includes(mapName)) {
    return (
      <div className="w-full">
        <EmptyState
          icon="alert"
          title="Radar tej mapy nie jest jeszcze sprawdzony."
          description="Generowanie z demek będzie dostępne po sprawdzeniu radaru. Wybierz inną mapę."
        />
      </div>
    )
  }

  // A link can carry a job of another map; its result must not pose as this one.
  const plays = result?.mapName === mapName ? result : undefined

  return (
    <div className="flex w-full flex-col gap-6">
      <GenerateForm isBusy={isBusy} onGenerate={generate} />

      <JobProgress job={job} isStarting={isStarting} />

      {error && <ErrorState message={error} />}

      {isExpired && !isStarting && (
        <EmptyState
          title="Wynik wygasł, wygeneruj ponownie."
          description="Ustaw opcje i kliknij „Generuj”."
        />
      )}

      {plays && jobId && !isStarting && (
        <>
          <ResultSummary plays={plays} />
          {(plays.nades.length > 0 || plays.nadesShortage) && (
            <NadeResults key={`n${jobId}`} plays={plays} jobId={jobId} />
          )}
          {(plays.tactics.length > 0 || plays.tacticsShortage) && (
            <TacticResults key={`t${jobId}`} plays={plays} jobId={jobId} />
          )}
        </>
      )}
    </div>
  )
}
