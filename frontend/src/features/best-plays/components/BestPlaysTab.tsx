import { useCallback } from 'react'
import { useSearchParams } from 'react-router-dom'
import { EmptyState } from '../../../components/ui/EmptyState'
import { ErrorState } from '../../../components/ui/ErrorState'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { useSwipe } from '../../../components/useSwipe'
import { BEST_PLAYS_SETTINGS } from '../../../constants'
import {
  BEST_PLAYS_VERSION,
  type BestPlays,
  type GenerateBestPlaysPayload,
} from '../../../services/bestPlaysApi'
import type { MapName } from '../../../services/nadesApi'
import { JobProgress } from '../../jobs/components/JobProgress'
import { mapSideLabels } from '../../map-strategy/labels'
import { useNades } from '../../nades/hooks/useNades'
import { plural } from '../../opponentReport/demoLabels'
import { useBestPlays } from '../hooks/useBestPlays'
import { DISCLAIMER, roundKindLabels } from '../labels'
import { GenerateForm } from './GenerateForm'
import { NadeResult } from './NadeResult'
import { ResultPager } from './ResultPager'
import { TacticResult } from './TacticResult'

type View = 'tactics' | 'nades'

/** One result at a time, tactics and grenades apart; the view and the item (from 1) live in the address. */
function Results({ plays, jobId }: { plays: BestPlays; jobId: string }) {
  const [searchParams, setSearchParams] = useSearchParams()
  const { data: library } = useNades({ mapName: plays.mapName })
  const requested = searchParams.get('view')
  const view: View =
    requested === 'tactics' || requested === 'nades'
      ? requested
      : plays.tactics.length > 0 || plays.nades.length === 0
        ? 'tactics'
        : 'nades'
  const count = view === 'tactics' ? plays.tactics.length : plays.nades.length
  const index = Math.max(0, Math.min(count - 1, Math.trunc(Number(searchParams.get('item')) || 1) - 1))
  const shortage = view === 'tactics' ? plays.tacticsShortage : plays.nadesShortage

  function go(nextView: View, nextIndex: number) {
    const next = new URLSearchParams(searchParams)
    next.set('view', nextView)
    next.set('item', String(nextIndex + 1))
    setSearchParams(next, { replace: true })
  }

  function show(nextIndex: number) {
    if (nextIndex >= 0 && nextIndex < count) go(view, nextIndex)
  }

  const swipe = useSwipe(
    () => show(index - 1),
    () => show(index + 1),
  )
  const tactic = view === 'tactics' ? plays.tactics[index] : undefined
  const nade = view === 'nades' ? plays.nades[index] : undefined

  return (
    <div className="flex w-full min-w-0 flex-col gap-3">
      {/* One bar, so that the radar below still fits on a laptop screen. */}
      <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
        <SegmentedControl
          label="Co pokazać"
          options={[
            { id: 'tactics', label: `Taktyki ${plays.tactics.length}` },
            { id: 'nades', label: `Granaty ${plays.nades.length}` },
          ]}
          value={view}
          onChange={(next: View) => go(next, 0)}
        />
        {count > 0 && (
          <ResultPager
            label={view === 'tactics' ? 'Taktyka' : 'Granat'}
            index={index}
            count={count}
            onChange={show}
            swipe={swipe}
          />
        )}
        <p className="text-sm text-text-muted">
          {plays.mapName} · {mapSideLabels[plays.side]}
          {plays.roundKind !== 'Any' && ` · ${roundKindLabels[plays.roundKind]}`} · z {plays.matches}{' '}
          {plural(plays.matches, 'meczu', 'meczów', 'meczów')} pro
          {plays.skippedMatches > 0 && ` (nie udało się odczytać: ${plays.skippedMatches})`}
        </p>
      </div>
      {shortage && (
        <p role="status" className="rounded-lg bg-warning-500/15 px-3 py-2 text-sm text-warning-300">
          {shortage}
        </p>
      )}
      {count === 0 ? (
        <EmptyState
          title={view === 'tactics' ? 'Brak taktyk.' : 'Brak granatów.'}
          description="Zmień stronę, rodzaj rundy, mapę lub liczbę wyników i kliknij „Generuj”."
        />
      ) : (
        <>
          {tactic && (
            <TacticResult
              key={`${jobId}:${tactic.id}`}
              tactic={tactic}
              plays={plays}
              savedKey={`${jobId}:tactic:${tactic.id}`}
              swipe={swipe}
            />
          )}
          {nade && (
            <NadeResult
              key={`${jobId}:${nade.id}`}
              nade={nade}
              plays={plays}
              savedKey={`${jobId}:nade:${nade.id}`}
              library={library}
              swipe={swipe}
            />
          )}
          <p className="text-xs text-text-subtle">{DISCLAIMER}</p>
        </>
      )}
    </div>
  )
}

/** Playbook "Z demek pro" tab (Coach/Manager): find the best tactics and grenades of pro demos on the chosen map. */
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

  // A result kept from before the current shape cannot be shown.
  const isOutdated = result !== undefined && result.version !== BEST_PLAYS_VERSION
  // A link can carry a job of another map; its result must not pose as this one.
  const plays = !isOutdated && result?.mapName === mapName ? result : undefined

  return (
    <div className="flex w-full flex-col gap-4">
      <GenerateForm isBusy={isBusy} shown={plays} onGenerate={generate} />

      <JobProgress job={job} isStarting={isStarting} />

      {error && <ErrorState message={error} />}

      {(isExpired || isOutdated) && !isStarting && (
        <EmptyState
          title="Wynik wygasł, wygeneruj ponownie."
          description="Ustaw opcje i kliknij „Generuj”."
        />
      )}

      {!jobId && !isStarting && (
        <EmptyState
          title="Nie ma jeszcze wyników."
          description="Wybierz stronę i rodzaj rundy, potem kliknij „Generuj”. Taktyki i granaty powstają z demek pro."
        />
      )}

      {plays && jobId && !isStarting && <Results key={jobId} plays={plays} jobId={jobId} />}
    </div>
  )
}
