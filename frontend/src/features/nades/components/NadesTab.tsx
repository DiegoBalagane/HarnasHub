import { useMemo } from 'react'
import { Button } from '../../../components/ui/Button'
import { EmptyState } from '../../../components/ui/EmptyState'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { MapName } from '../../../services/nadesApi'
import { MapGrid } from '../../map-pool/components/MapGrid'
import { filterNades } from '../filterNades'
import { useNadeFilters } from '../hooks/useNadeFilters'
import { useNades } from '../hooks/useNades'
import { NadeFilterBar } from './NadeFilterBar'
import { NadeLibrary } from './NadeLibrary'
import { NadeMapView } from './NadeMapView'
import { NadeVideoUsageBar } from './NadeVideoUsageBar'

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

/** Playbook "Granaty" tab: filters shared by the list and radar views. */
export function NadesTab({ mapName, onPickMap }: NadesTabProps) {
  const { filters, view, isFiltered, setSide, setQuery, setView, toggleType, clear } = useNadeFilters()
  // One request per map; filtering happens here so switching filters is instant.
  const { data: nades, isLoading, isError } = useNades({ mapName })
  const shown = useMemo(() => nades && filterNades(nades, filters), [nades, filters])
  const needsMap = view === 'map' && !mapName

  return (
    <>
      <SegmentedControl label="Widok granatów" options={views} value={view} onChange={setView} />

      {needsMap ? (
        <MapGrid onSelect={onPickMap} hint="Wybierz mapę, aby zobaczyć granaty na radarze." />
      ) : (
        <>
          <NadeFilterBar
            filters={filters}
            isFiltered={isFiltered}
            resultCount={shown?.length}
            onSide={setSide}
            onToggleType={toggleType}
            onQuery={setQuery}
            onClear={clear}
          />

          <NadeVideoUsageBar />

          {isLoading && <SectionLoading label="Ładowanie granatów…" />}
          {isError && <SectionError message="Nie udało się pobrać granatów." />}
          {nades?.length === 0 && (
            <EmptyState
              title={mapName ? 'Brak granatów na tej mapie.' : 'Biblioteka granatów jest pusta.'}
              description="Dodaj pierwszy przyciskiem „+ Dodaj granat”."
            />
          )}
          {!!nades?.length && shown?.length === 0 && (
            <EmptyState
              title="Nic nie pasuje do filtrów."
              action={
                <Button variant="secondary" onClick={clear}>
                  Pokaż wszystkie
                </Button>
              }
            />
          )}

          {shown &&
            (view === 'list' ? (
              <NadeLibrary nades={shown} resetKey={`${mapName}/${JSON.stringify(filters)}`} />
            ) : (
              mapName && <NadeMapView key={mapName} mapName={mapName} nades={shown} />
            ))}
        </>
      )}
    </>
  )
}
