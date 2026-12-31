import { useSearchParams } from 'react-router-dom'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import { MapPoolOverview } from '../../map-pool/components/MapPoolOverview'
import { MapRadarView } from '../../map-strategy/components/MapRadarView'
import { mapSideLabels, mapSides } from '../../map-strategy/labels'
import { MapRules } from './MapRules'
import { MapStatusBar } from './MapStatusBar'
import { MyMapTasks } from './MyMapTasks'

interface MapOverviewTabProps {
  /** Map picked on the Playbook page; undefined shows the whole pool to pick from. */
  mapName?: MapName
  onSelectMap: (map: MapName) => void
}

const sideOptions = mapSides.map((side) => ({ id: side, label: side }))

/** Playbook "Mapa" tab: everything about one map on one screen, for the side in the `side` query parameter. */
export function MapOverviewTab({ mapName, onSelectMap }: MapOverviewTabProps) {
  const [searchParams, setSearchParams] = useSearchParams()
  const side: MapSide = searchParams.get('side') === 'T' ? 'T' : 'CT'

  function selectSide(next: MapSide) {
    const params = new URLSearchParams(searchParams)
    params.set('side', next)
    setSearchParams(params, { replace: true })
  }

  if (!mapName) {
    return (
      <div className="flex w-full flex-col gap-3">
        <MapPoolOverview onSelectMap={onSelectMap} />
        <p className="text-sm text-text-muted">Wybierz mapę, aby zobaczyć swoje zadania.</p>
      </div>
    )
  }

  return (
    <div key={mapName} className="flex w-full flex-col gap-4">
      <MapStatusBar mapName={mapName} />
      <div className="flex flex-wrap items-center gap-3">
        <SegmentedControl label="Strona" options={sideOptions} value={side} onChange={selectSide} />
        <span className="text-sm text-text-muted">{mapSideLabels[side]}</span>
      </div>
      <MyMapTasks mapName={mapName} side={side} />
      <MapRules mapName={mapName} side={side} />
      <section aria-labelledby="map-positions" className="flex w-full flex-col gap-3">
        <h2 id="map-positions" className="font-semibold">
          Pozycje drużyny
        </h2>
        <MapRadarView mapName={mapName} side={side} />
      </section>
    </div>
  )
}
