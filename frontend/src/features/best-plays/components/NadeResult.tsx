import { useMemo } from 'react'
import { Link } from 'react-router-dom'
import { Button } from '../../../components/ui/Button'
import type { SwipeHandlers } from '../../../components/useSwipe'
import type { BestNade, BestPlays } from '../../../services/bestPlaysApi'
import type { NadeEntry } from '../../../services/nadesApi'
import { AimArrow } from '../../nades/components/AimArrow'
import { HowToThrow } from '../../nades/components/HowToThrow'
import { ThrowRadar, type RadarThrow } from '../../nades/components/ThrowRadar'
import { formatRoundTime } from '../../tactics/components/import/demoImport'
import { radarLayout } from '../../tactics/components/playback/radarLayout'
import { useSaveBestNade } from '../hooks/useBestPlays'
import {
  comparedToAverage,
  formatPercent,
  formatPerThrow,
  nadeSummary,
  NADE_HEADER_HEIGHT,
  proMatches,
} from '../labels'
import { toNadePayload } from '../payloads'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'
import { EvidenceBadge } from './EvidenceBadge'

/** The numbers behind a grenade, folded away until asked for. */
function NadeDetails({ nade }: { nade: BestNade }) {
  const rows: [string, string][] = [
    ['Widziane w', proMatches(nade.series)],
    [
      'Wygrane rundy',
      `${formatPercent(nade.winRate)} (zwykle przy takim ekwipunku ${formatPercent(nade.expectedWinRate)})`,
    ],
  ]
  if (nade.type === 'Flash') {
    rows.push(['Oślepieni rywale na rzut', formatPerThrow(nade.enemiesBlinded)])
    rows.push(['Oślepieni swoi na rzut', formatPerThrow(nade.teammatesBlinded)])
  }
  if (nade.type === 'Frag' || nade.type === 'Molotov') {
    rows.push(['Obrażenia na rzut', formatPerThrow(nade.damage)])
  }

  return (
    <details className="text-sm">
      <summary className="flex min-h-11 cursor-pointer items-center text-text-muted">Szczegóły</summary>
      <div className="flex flex-col gap-2">
        <p>{comparedToAverage(nade.chanceChange)}</p>
        <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1">
          {rows.map(([term, value]) => (
            <div key={term} className="contents">
              <dt className="text-text-muted">{term}</dt>
              <dd>{value}</dd>
            </div>
          ))}
        </dl>
      </div>
    </details>
  )
}

/** Props of {@link NadeResult}. */
interface NadeResultProps {
  nade: BestNade
  plays: Pick<BestPlays, 'mapName' | 'side' | 'roundKind'>
  savedKey: string
  /** Library entries of the map, to link the entry this grenade already has. */
  library: NadeEntry[] | undefined
  /** Swiping the text changes the result; the radar is left to tapping. */
  swipe: SwipeHandlers
}

/** One recommended grenade: its flight on the radar, how to throw it and "save to library". */
export function NadeResult({ nade, plays, savedKey, library, swipe }: NadeResultProps) {
  const save = useSaveBestNade(savedKey)
  const entryId = useSavedPlaysStore((state) => state.saved[savedKey]) ?? nade.existingNadeId
  const entry = library?.find((candidate) => candidate.id === entryId)
  // A loaded library without the entry means it was deleted since, so it can be saved again.
  const isInLibrary = entryId !== null && (library === undefined || entry !== undefined)
  const libraryParams = new URLSearchParams({ tab: 'nades', map: plays.mapName })
  if (entry) libraryParams.set('q', entry.title)

  const from = useMemo(() => ({ x: nade.throwX, y: nade.throwY }), [nade])
  const throws = useMemo<RadarThrow[]>(
    () => [{ id: 'nade', type: nade.type, from, to: { x: nade.landX, y: nade.landY }, label: nade.title }],
    [nade, from],
  )

  return (
    <article className="flex w-full min-w-0 flex-col gap-3">
      <header className="flex flex-col gap-1" {...swipe}>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="min-w-0 text-lg font-semibold break-words">{nade.title}</h2>
          <EvidenceBadge evidence={nade.evidence} />
        </div>
        <p className="text-sm text-text-muted">
          Zwykle rzucany ok. {formatRoundTime(nade.medianSecond)} od startu rundy.
        </p>
        <p className="text-sm">{nadeSummary(nade, plays.roundKind)}</p>
      </header>

      <div {...radarLayout(plays.mapName, NADE_HEADER_HEIGHT)}>
        <div className="mx-auto flex w-full max-w-3xl min-w-0 flex-col gap-1">
          <ThrowRadar mapName={plays.mapName} throws={throws}>
            {nade.lineup && <AimArrow mapName={plays.mapName} from={from} lineup={nade.lineup} />}
          </ThrowRadar>
          <p className="text-xs text-text-muted">
            Kropka = skąd rzucasz, duży znacznik = gdzie spada
            {nade.lineup && ', biała strzałka = w którą stronę celować'}.
          </p>
        </div>

        <div
          className="flex min-w-0 flex-col gap-3 lg:max-h-[calc(var(--radar-h)+1.5rem)] lg:overflow-y-auto"
          {...swipe}
        >
          {nade.purpose && (
            <p className="text-sm break-words">
              <strong>Po co:</strong> {nade.purpose}
            </p>
          )}
          <section aria-label="Jak rzucić" className="flex flex-col gap-2">
            <h3 className="font-semibold">Jak rzucić</h3>
            <HowToThrow
              mapName={plays.mapName}
              type={nade.type}
              lineup={nade.lineup}
              from={from}
              zone={nade.throwZone}
              showRadar={false}
            />
          </section>

          {save.error && (
            <p role="alert" className="text-sm text-danger-400">
              {save.error.message}
            </p>
          )}
          {isInLibrary ? (
            <Link
              to={`/playbook?${libraryParams}`}
              className="flex min-h-11 items-center text-sm text-primary-400 underline"
            >
              Jest w bibliotece — otwórz i dodaj film
            </Link>
          ) : (
            <Button
              className="self-start"
              isLoading={save.isPending}
              onClick={() => save.mutate(toNadePayload(plays, nade))}
            >
              Zapisz do biblioteki
            </Button>
          )}
          <NadeDetails nade={nade} />
        </div>
      </div>
    </article>
  )
}
