import { useState } from 'react'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { MapName } from '../../../services/nadesApi'
import { MapGrid } from '../../map-pool/components/MapGrid'
import { NadeLibrary } from './NadeLibrary'
import { NadeMapView } from './NadeMapView'

const views = [
  { id: 'list', label: 'Lista' },
  { id: 'map', label: 'Mapa' },
] as const

interface NadesTabProps {
  /** Map picked on the Playbook page; undefined lists every map. */
  mapName?: MapName
  /** Sets the Playbook map when the radar view needs one. */
  onPickMap: (map: MapName | undefined) => void
}

/** Playbook "Granaty" tab: list/radar toggle. */
export function NadesTab({ mapName, onPickMap }: NadesTabProps) {
  const [view, setView] = useState<'list' | 'map'>('list')

  return (
    <>
      <SegmentedControl label="Widok granatów" options={views} value={view} onChange={setView} />
      {view === 'list' ? (
        <NadeLibrary mapName={mapName} />
      ) : mapName ? (
        <NadeMapView key={mapName} mapName={mapName} />
      ) : (
        <MapGrid onSelect={onPickMap} hint="Wybierz mapę, aby zobaczyć granaty na radarze." />
      )}
    </>
  )
}
