import { memo } from 'react'
import type { ActiveLineup, MapComfort, MapComparison } from '../../../services/opponentReportApi'
import { vetoActionClasses, vetoRecommendationLabels } from '../../veto/labels'
import { comfortLabel, comfortTitle } from '../individualForm'
import { advantageClass, confidenceLabels, formatPercent, formatSigned, predictionLabels } from '../labels'
import { lifetimeLabel, lifetimeTitle, ourSampleNote, ourTitle, teamGamesSplitLabel } from '../lineup'

/** Map matrix: their games and win rate vs ours, their solo comfort, the smoothed advantage, its confidence, their expected move and our recommendation. */
export const MapMatrix = memo(function MapMatrix({
  maps,
  comfort = [],
  lineup,
}: {
  maps: MapComparison[]
  comfort?: MapComfort[]
  /** Their lineup — labels the official vs "together" split of their games. */
  lineup?: ActiveLineup | null
}) {
  const comfortByMap = new Map(comfort.map((c) => [c.mapName, c]))
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-medium">Mapy: oni vs my</h2>
      <details className="text-sm text-text-muted">
        <summary className="flex min-h-11 cursor-pointer items-center">Jak to liczymy?</summary>
        <p className="pb-2">
          Oni — mecze oficjalne ich drużyny FACEIT (ESEA, puchary; wszystkie sezony, nowsze ważą więcej) plus
          mecze, w których ≥ 3 graczy z aktualnego składu grało razem; członkowie drużyny spoza składu nie
          tworzą meczu drużynowego. My — FACEIT plus wyniki zapisane w HarnasHub. Komfort solo — ilu
          ocenionych graczy rywala gra mapę regularnie w meczach solo (≥ 3) i ilu jej unika (0–1). Przewaga
          liczona z wygładzonego WR (małe próbki ciągnięte do 50%, lekko przesunięte formą solo; nowsze mecze
          ważą więcej). Poniżej 5 meczów na mapie bilans jest tylko pokazywany („za mało danych”), a o naszych
          pickach/banach decyduje pula map. Doświadczenie (lifetime) — suma meczów i śr. K/D składu na FACEIT,
          jak w pokoju meczu; najniższa waga.
        </p>
      </details>
      <ul className="grid min-w-0 gap-2 md:grid-cols-2 xl:grid-cols-3">
        {maps.map((map) => (
          <MapCard
            key={map.mapName}
            map={map}
            comfort={comfortByMap.get(map.mapName)}
            split={teamGamesSplitLabel(map, lineup)}
          />
        ))}
      </ul>
    </section>
  )
})

/** One map of the matrix; reasons sit under the recommendation. */
const MapCard = memo(function MapCard({
  map,
  comfort,
  split,
}: {
  map: MapComparison
  comfort: MapComfort | undefined
  split: string | null
}) {
  const comfortText = comfortLabel(comfort)
  const sampleNote = ourSampleNote(map)
  return (
    <li className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-3 text-sm">
      <div className="flex items-center justify-between gap-2">
        <h3 className="text-base font-semibold">{map.mapName}</h3>
        <span className={`rounded-full border px-2 py-0.5 text-xs ${vetoActionClasses[map.recommendation]}`}>
          {vetoRecommendationLabels[map.recommendation]}
        </span>
      </div>
      <p className={`font-medium tabular-nums ${advantageClass(map.advantage)}`}>
        Przewaga {formatSigned(map.advantage)} pp
        <span className="ml-2 text-xs font-normal text-text-muted">
          pewność: {confidenceLabels[map.confidence]}
        </span>
      </p>
      <dl className="grid grid-cols-2 gap-2 tabular-nums">
        <div className="min-w-0" title={trendTitle(map)}>
          <dt className="text-xs text-text-subtle">Oni</dt>
          <dd>
            {map.theirGames} · {formatPercent(map.theirWinRate)}
            {map.theirGames > 0 && (
              <span className="block text-xs text-text-subtle">
                {Math.round(map.theirShare)}% meczów{map.theirLowSample && ', mała próba'}
              </span>
            )}
            {split && <span className="block text-xs text-text-subtle">{split}</span>}
          </dd>
        </div>
        <div className="min-w-0" title={ourTitle(map)}>
          <dt className="text-xs text-text-subtle">My</dt>
          <dd>
            {map.ourGames} · {formatPercent(map.ourWinRate)}
            {sampleNote && <span className="block text-xs text-warning-300">{sampleNote}</span>}
          </dd>
        </div>
      </dl>
      <p className="text-xs break-words text-text-muted">
        Doświadczenie oni / my:{' '}
        <span title={lifetimeTitle(map.theirLifetime, 'oni')}>{lifetimeLabel(map.theirLifetime)}</span>
        {' / '}
        <span title={lifetimeTitle(map.ourLifetime, 'my')}>{lifetimeLabel(map.ourLifetime)}</span>
      </p>
      <p
        className="text-xs break-words text-text-muted"
        title={comfort && comfortText ? comfortTitle(comfort) : undefined}
      >
        Komfort solo: {comfortText ?? '—'}
      </p>
      <p className="text-xs break-words text-text-muted" title={map.predictionReason}>
        Oni prawdopodobnie: {predictionLabels[map.prediction]}
      </p>
      {map.vetoReasons.length > 0 && (
        <details className="text-xs text-text-muted">
          <summary className="flex min-h-9 cursor-pointer items-center">Dlaczego tak?</summary>
          <ul className="list-disc pl-5">
            {map.vetoReasons.map((reason) => (
              <li key={reason}>{reason}</li>
            ))}
          </ul>
        </details>
      )}
    </li>
  )
})

/** Tooltip with the round difference, trend and last game of their side. */
function trendTitle(map: MapComparison): string {
  if (map.theirGames === 0) return 'Nie grali tej mapy w ostatnich 120 dniach'
  const parts = [`Średnia różnica rund: ${map.theirAvgRoundDiff ?? 0}`]
  if (map.theirTrend !== null)
    parts.push(`Trend (ostatnie 5 vs wcześniej): ${formatSigned(map.theirTrend)} pp`)
  if (map.theirLastPlayedAtUtc)
    parts.push(`Ostatnio: ${new Date(map.theirLastPlayedAtUtc).toLocaleDateString('pl-PL')}`)
  return parts.join('\n')
}
