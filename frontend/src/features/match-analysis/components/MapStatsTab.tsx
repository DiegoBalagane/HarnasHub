import { memo } from 'react'
import { Link } from 'react-router-dom'
import type { MapAnalytics, SiteStat, WinRate } from '../../../services/matchAnalysisApi'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useMapAnalytics } from '../hooks/useMatchAnalysis'
import { plural } from '../../opponentReport/demoLabels'
import { buyTypeLabels, insightToneLabels, insightToneStyles } from '../labels'
import { TacticEffectivenessSection } from '../../tactics/components/TacticEffectivenessSection'
import { SectionLoading } from '../../../components/ui/SectionStates'
import { ProInsightCard } from './ProInsightCard'
import { ProOtherSections } from './ProOtherSections'
import { ProStatusNote } from './ProStatusNote'

interface MapStatsTabProps {
  mapName: MapName
}

const percent = (part: number, total: number) => (total === 0 ? '—' : `${Math.round((100 * part) / total)}%`)

function RateCard({ label, rate }: { label: string; rate: WinRate }) {
  return (
    <div className="rounded-xl bg-surface-card p-3">
      <p className="text-xs text-text-subtle">{label}</p>
      <p className="text-xl font-semibold">{percent(rate.won, rate.total)}</p>
      <p className="text-xs text-text-subtle">
        {rate.won}/{rate.total} rund
      </p>
    </div>
  )
}

function SiteList({ title, sites, unit }: { title: string; sites: SiteStat[]; unit: string }) {
  const total = sites.reduce((sum, site) => sum + site.total, 0)
  return (
    <div className="rounded-xl bg-surface-card p-3">
      <h3 className="text-sm font-medium">{title}</h3>
      {sites.length === 0 ? (
        <p className="mt-1 text-sm text-text-subtle">Brak danych.</p>
      ) : (
        <ul className="mt-1 flex flex-col gap-1 text-sm text-text-muted">
          {sites.map((site) => (
            <li key={site.site ?? 'unknown'} className="flex justify-between">
              <span>
                {site.site ? `Strefa ${site.site}` : 'Nieznana strefa'} · {unit}: {site.total} (
                {percent(site.total, total)})
              </span>
              <span>wygrane {percent(site.won, site.total)}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function Content({ data }: { data: MapAnalytics }) {
  const rated = (data.comparisons ?? []).filter((c) => c.verdict === 'Worse' || c.verdict === 'Better')
  rated.sort((a, b) => Number(a.verdict === 'Better') - Number(b.verdict === 'Better'))
  // With comparisons from the server their cards replace the insights made from them.
  const facts = data.comparisons ? data.insights.filter((i) => !i.comparison) : data.insights

  return (
    <div className="flex flex-col gap-5">
      <p className="text-sm text-text-muted">
        Na podstawie {data.matchesAnalyzed} {data.matchesAnalyzed === 1 ? 'meczu' : 'meczów'} z demką (
        {data.roundsAnalyzed} {plural(data.roundsAnalyzed, 'runda', 'rundy', 'rund')})
        {data.matchesSkipped > 0 && `, pominięto ${data.matchesSkipped} (brak rozpoznanej drużyny lub pliku)`}
        .
      </p>

      <ProStatusNote status={data.proStatus} mapName={data.map} scope="map" hasVerdict={rated.length > 0} />

      {rated.length > 0 && (
        <ul className="grid gap-2 md:grid-cols-2">
          {rated.map((comparison) => {
            const insight = data.insights.find((i) => i.code === comparison.code)
            return (
              <ProInsightCard
                key={comparison.code}
                comparison={comparison}
                mapName={data.map}
                title={insight?.title}
                detail={insight?.detail}
              />
            )
          })}
        </ul>
      )}

      <ProOtherSections comparisons={data.comparisons ?? []} mapName={data.map} />

      {facts.length > 0 && (
        <ul className="grid gap-2 md:grid-cols-2">
          {facts.map((insight) => (
            <li key={insight.code} className={`rounded-xl border p-3 ${insightToneStyles[insight.tone]}`}>
              {insightToneLabels[insight.tone] && (
                <p className="text-xs font-semibold text-text-muted">{insightToneLabels[insight.tone]}</p>
              )}
              <p className="font-medium">{insight.title}</p>
              <p className="mt-1 text-sm text-text-muted">{insight.detail}</p>
            </li>
          ))}
        </ul>
      )}

      <div className="grid gap-2 sm:grid-cols-3">
        <RateCard label="Wygrane rundy w ataku (T)" rate={data.tSide} />
        <RateCard label="Wygrane rundy w obronie (CT)" rate={data.ctSide} />
        <RateCard label="Wygrane rundy pistoletowe" rate={data.pistol} />
      </div>

      <div className="grid gap-2 md:grid-cols-2">
        <SiteList title="Ataki na strefy bomby (T)" sites={data.tSites} unit="podłożenia" />
        <SiteList title="Odbijanie stref (CT)" sites={data.ctRetakes} unit="podłożenia rywala" />
      </div>

      <div className="grid gap-2 md:grid-cols-2">
        <div className="rounded-xl bg-surface-card p-3">
          <h3 className="text-sm font-medium">Skuteczność wg zakupu</h3>
          <ul className="mt-1 flex flex-col gap-1 text-sm text-text-muted">
            {data.buyTypes.map((buy) => (
              <li key={buy.buyType} className="flex justify-between">
                <span>{buyTypeLabels[buy.buyType]}</span>
                <span>
                  {buy.won}/{buy.total} ({percent(buy.won, buy.total)})
                </span>
              </li>
            ))}
          </ul>
        </div>
        <div className="rounded-xl bg-surface-card p-3">
          <h3 className="text-sm font-medium">Pomszczenia i clutche</h3>
          <p className="mt-1 text-sm text-text-muted">
            Zgony pomszczone przez kolegę (≤ 5 s): {data.trades.ourTradedDeaths}/{data.trades.ourDeaths} (
            {percent(data.trades.ourTradedDeaths, data.trades.ourDeaths)})
          </p>
          <ul className="mt-1 text-sm text-text-muted">
            {data.topClutchers.map((player) => (
              <li key={player.steamId64}>
                {player.name}: clutche {player.won}/{player.attempts}
              </li>
            ))}
          </ul>
        </div>
      </div>

      {data.openings.length > 0 && (
        <div className="rounded-xl bg-surface-card p-3">
          <h3 className="text-sm font-medium">Otwierające pojedynki wg strefy</h3>
          <ul className="mt-1 grid gap-x-8 gap-y-1 text-sm text-text-muted md:grid-cols-2">
            {data.openings.map((zone) => (
              <li key={`${zone.side}-${zone.zone}`} className="flex justify-between">
                <span>
                  {zone.side} · {zone.zone ?? 'poza strefami'}
                </span>
                <span>
                  {zone.won}–{zone.lost} ({percent(zone.won, zone.won + zone.lost)})
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  )
}

/** Playbook "Statystyki map" tab: multi-match aggregates and insights for the selected map. */
export const MapStatsTab = memo(function MapStatsTab({ mapName }: MapStatsTabProps) {
  return (
    <div className="flex flex-col gap-4">
      <MapAnalyticsBody mapName={mapName} />
      <TacticEffectivenessSection mapName={mapName} />
    </div>
  )
})

/** Multi-match aggregates of the selected map, or why there are none. */
function MapAnalyticsBody({ mapName }: { mapName: MapName }) {
  const { data, isLoading, error } = useMapAnalytics(mapName)
  const canAddDemo = useIsCoachOrManager()

  if (isLoading) {
    return <SectionLoading label="Ładowanie statystyk…" compact />
  }

  if (error) {
    return <p className="text-sm text-danger-400">{error.message}</p>
  }

  if (!data || data.matchesAnalyzed === 0) {
    return (
      <p className="text-sm text-text-muted">
        Brak przeanalizowanych demek na tej mapie.{' '}
        {canAddDemo ? (
          <Link to="/results" className="text-primary-400 hover:underline">
            Dołącz demkę do wyniku meczu
          </Link>
        ) : (
          'Demki dodaje trener lub manager.'
        )}
      </p>
    )
  }

  return <Content data={data} />
}
