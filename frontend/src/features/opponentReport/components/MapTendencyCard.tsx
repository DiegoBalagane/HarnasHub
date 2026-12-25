import { memo } from 'react'
import type { MapTendencies } from '../../../services/opponentDemosApi'
import { plural } from '../demoLabels'
import { GrenadeClusterList } from './GrenadeClusterList'
import { TendencyRadar } from './TendencyRadar'
import { TendencySideColumns } from './TendencySideColumns'

interface MapTendencyCardProps {
  opponentName: string
  tendencies: MapTendencies
  canManage: boolean
}

/** Collapsed "Szczegóły: <mapa>" of one map: mini radar, side distributions and repeated grenades. */
export const MapTendencyCard = memo(function MapTendencyCard({
  opponentName,
  tendencies,
  canManage,
}: MapTendencyCardProps) {
  return (
    <details className="rounded-lg border border-surface-border p-4">
      <summary className="flex min-h-11 cursor-pointer flex-wrap items-center gap-x-2 text-base font-semibold">
        Szczegóły: {tendencies.mapName}
        <span className="text-sm font-normal text-text-muted">
          (z {tendencies.demos} {plural(tendencies.demos, 'demki', 'demek', 'demek')}, {tendencies.rounds}{' '}
          {plural(tendencies.rounds, 'runda', 'rundy', 'rund')})
        </span>
      </summary>

      <div className="flex min-w-0 flex-col gap-4 pt-3">
        {!tendencies.hasZones && (
          <span className="text-xs text-warning-300">Mapa bez stref — strefy i ustawienia niedostępne.</span>
        )}
        <div className="grid gap-4 lg:grid-cols-[minmax(0,24rem)_1fr]">
          <TendencyRadar tendencies={tendencies} />
          <div className="flex flex-col gap-2">
            <span className="text-xs uppercase tracking-wide text-text-subtle">Powtarzalne granaty T</span>
            <GrenadeClusterList
              opponentName={opponentName}
              mapName={tendencies.mapName}
              clusters={tendencies.t.grenadeClusters}
              canManage={canManage}
            />
          </div>
        </div>
        <TendencySideColumns t={tendencies.t} ct={tendencies.ct} />
      </div>
    </details>
  )
})
