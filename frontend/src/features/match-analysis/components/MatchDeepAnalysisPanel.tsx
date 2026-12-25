import { memo } from 'react'
import type { MatchAnalysis } from '../../../services/matchAnalysisApi'
import type { MapName } from '../../../services/nadesApi'
import { isMissingTimeline, useMatchDeepAnalysis } from '../hooks/useMatchAnalysis'
import { ClutchSection } from './ClutchSection'
import { GrenadeLibrarySection } from './GrenadeLibrarySection'
import { OpeningDuelsMap } from './OpeningDuelsMap'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'

interface MatchDeepAnalysisPanelProps {
  matchResultId: string
}

const percent = (part: number, total: number) => (total === 0 ? '—' : `${Math.round((100 * part) / total)}%`)

function Stat({ label, value, hint }: { label: string; value: string; hint?: string }) {
  return (
    <div className="min-w-0 rounded-xl bg-surface-card p-3">
      <p className="text-xs text-text-subtle">{label}</p>
      <p className="text-xl font-semibold">{value}</p>
      {hint && <p className="text-xs text-text-subtle">{hint}</p>}
    </div>
  )
}

function SummarySection({ analysis }: { analysis: MatchAnalysis }) {
  const { trades, clutches, flashes } = analysis
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Trade’y, clutche i flashe</h2>
      <div className="grid gap-2 sm:grid-cols-2 xl:grid-cols-4">
        <Stat
          label="Zgony pomszczone przez kolegę"
          value={percent(trades.ourTradedDeaths, trades.ourDeaths)}
          hint={`${trades.ourTradedDeaths} z ${trades.ourDeaths} naszych zgonów kolega zabił zabójcę w ≤ 5 s (rywale: ${percent(trades.opponentTradedDeaths, trades.opponentDeaths)})`}
        />
        <Stat
          label="Pomszczenia (trade)"
          value={String(trades.ourTradeKills)}
          hint="zabity rywal, który chwilę wcześniej (≤ 5 s) zabił naszego"
        />
        <Stat
          label="Clutche"
          value={`${clutches.ourWon}/${clutches.ourAttempts}`}
          hint={`rywale: ${clutches.opponentWon}/${clutches.opponentAttempts}`}
        />
        <Stat
          label="Flashe"
          value={flashes.hasData ? String(flashes.enemiesFlashed) : '—'}
          hint={
            flashes.hasData
              ? `wrogów oślepionych, swoich: ${flashes.teamFlashes}`
              : 'brak danych — podmień demkę'
          }
        />
      </div>
    </section>
  )
}

function OpeningsSection({ analysis }: { analysis: MatchAnalysis }) {
  const { openings, mapName } = analysis
  if (openings.duels.length === 0) {
    return null
  }

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Otwierające pojedynki</h2>
      <div className="grid gap-4 md:grid-cols-2">
        {mapName && <OpeningDuelsMap mapName={mapName} duels={openings.duels} />}
        <div className="flex min-w-0 flex-col gap-1 text-sm">
          <p className="flex justify-between gap-3 px-3 text-xs text-text-subtle">
            <span>Strona · strefa</span>
            <span>wygrane–przegrane</span>
          </p>
          <ul aria-label="Strefy otwarć" className="flex flex-col gap-1">
            {[...openings.buckets]
              .sort((a, b) => b.won + b.lost - (a.won + a.lost))
              .map((bucket) => (
                <li
                  key={`${bucket.side}-${bucket.zone}`}
                  className="flex min-w-0 justify-between gap-3 rounded-lg bg-surface-card px-3 py-2"
                >
                  <span className="min-w-0 break-words">
                    {bucket.side} · {bucket.zone ?? 'poza strefami'}
                  </span>
                  <span className="whitespace-nowrap text-text-muted">
                    {bucket.won}–{bucket.lost} ({percent(bucket.won, bucket.won + bucket.lost)})
                  </span>
                </li>
              ))}
          </ul>
        </div>
      </div>
    </section>
  )
}

/** Deep match analysis shown under the insights: trades, clutches, flashes, opening-duel mini-radar and grenades vs library. */
export const MatchDeepAnalysisPanel = memo(function MatchDeepAnalysisPanel({
  matchResultId,
}: MatchDeepAnalysisPanelProps) {
  const { data: analysis, isLoading, error } = useMatchDeepAnalysis(matchResultId)

  if (isLoading) {
    return <SectionLoading label="Ładowanie analizy…" compact />
  }

  if (isMissingTimeline(error)) {
    return null
  }

  if (error) {
    return <SectionError message={error.message} compact />
  }

  if (!analysis) {
    return null
  }

  return (
    <div className="flex flex-col gap-6">
      <SummarySection analysis={analysis} />
      <ClutchSection matchResultId={matchResultId} clutches={analysis.clutches} />
      <OpeningsSection analysis={analysis} />
      {analysis.grenades && analysis.mapName && (
        <GrenadeLibrarySection mapName={analysis.mapName as MapName} comparison={analysis.grenades} />
      )}
    </div>
  )
})
