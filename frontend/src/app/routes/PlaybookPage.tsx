import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Button } from '../../components/ui/Button'
import { PageHeader } from '../../components/ui/PageHeader'
import { Sheet } from '../../components/ui/Sheet'
import { Tabs } from '../../components/ui/Tabs'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { BestPlaysTab } from '../../features/best-plays/components/BestPlaysTab'
import { AnalysisBoardsSection } from '../../features/analysis-boards/components/AnalysisBoardsSection'
import { MapGrid } from '../../features/map-pool/components/MapGrid'
import { MapPoolOverview } from '../../features/map-pool/components/MapPoolOverview'
import { MapRadarView } from '../../features/map-strategy/components/MapRadarView'
import { MapStatsTab } from '../../features/match-analysis/components/MapStatsTab'
import { MaterialsTab } from '../../features/materials/components/MaterialsTab'
import { NadesTab } from '../../features/nades/components/NadesTab'
import { nadeFilterParams } from '../../features/nades/hooks/useNadeFilters'
import { mapNames } from '../../features/nades/labels'
import { TacticsTab } from '../../features/tactics/components/TacticsTab'
import type { MapName } from '../../services/nadesApi'
import { PlaybookActions } from './PlaybookActions'

/** Playbook tab ids, used as the `tab` query parameter (also targeted by the legacy route redirects). */
const playbookTabs = [
  { id: 'positions', label: 'Pozycje' },
  { id: 'nades', label: 'Granaty' },
  { id: 'tactics', label: 'Taktyki' },
  { id: 'best', label: 'Z demek' },
  { id: 'boards', label: 'Tablice taktyczne' },
  { id: 'materials', label: 'Materiały' },
  { id: 'pool', label: 'Pula map' },
  { id: 'stats', label: 'Statystyki map' },
] as const

type PlaybookTabId = (typeof playbookTabs)[number]['id']

/** Everything strategic in one place: one map choice for all tabs; map, tab and the open item live in the URL. */
export function PlaybookPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [isPickingMap, setIsPickingMap] = useState(false)
  const mapName = mapNames.find((map) => map === searchParams.get('map'))
  const canManage = useIsCoachOrManager()
  // The generator is staff-only; a player following a link lands on the default tab.
  const tabs = canManage ? playbookTabs : playbookTabs.filter((candidate) => candidate.id !== 'best')
  const tab: PlaybookTabId =
    tabs.find((candidate) => candidate.id === searchParams.get('tab'))?.id ?? 'positions'

  function selectMap(map: MapName | undefined) {
    const next = new URLSearchParams(searchParams)
    if (map) next.set('map', map)
    else next.delete('map')
    // A generated result belongs to one map.
    next.delete('job')
    // On the grenade tab `view` is list or map, and the map is often picked from the map view itself.
    if (tab !== 'nades') next.delete('view')
    next.delete('item')
    next.delete('step')
    setSearchParams(next, { replace: true })
    setIsPickingMap(false)
  }

  function selectTab(id: PlaybookTabId) {
    const next = new URLSearchParams(searchParams)
    next.set('tab', id)
    next.delete('tactic')
    next.delete('step')
    next.delete('view')
    next.delete('item')
    next.delete('board')
    for (const param of nadeFilterParams) next.delete(param)
    setSearchParams(next)
  }

  const mapRequired = (hint: string) => <MapGrid onSelect={selectMap} hint={hint} />

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Playbook"
        actions={
          <>
            {tab !== 'materials' && (
              <Button variant="secondary" aria-haspopup="dialog" onClick={() => setIsPickingMap(true)}>
                Mapa: {mapName ?? 'wszystkie'}
              </Button>
            )}
            <PlaybookActions tab={tab} mapName={mapName} />
          </>
        }
      />

      <Tabs tabs={tabs} value={tab} onChange={selectTab} idBase="playbook" />

      <div
        id="playbook-panel"
        role="tabpanel"
        aria-labelledby={`playbook-tab-${tab}`}
        className="flex flex-col items-start gap-4"
      >
        {tab === 'positions' &&
          (mapName ? (
            <MapRadarView mapName={mapName} />
          ) : (
            mapRequired(`Wybierz mapę, aby ${canManage ? 'ustawić' : 'zobaczyć'} pozycje.`)
          ))}
        {tab === 'nades' && <NadesTab mapName={mapName} onPickMap={selectMap} />}
        {tab === 'tactics' && <TacticsTab mapName={mapName} />}
        {tab === 'best' &&
          (mapName ? (
            <BestPlaysTab key={mapName} mapName={mapName} />
          ) : (
            mapRequired('Wybierz mapę, aby wygenerować zagrania z demek.')
          ))}
        {tab === 'boards' && <AnalysisBoardsSection mapName={mapName} />}
        {tab === 'materials' && <MaterialsTab />}
        {tab === 'pool' && <MapPoolOverview mapName={mapName} />}
        {tab === 'stats' &&
          (mapName ? (
            <MapStatsTab mapName={mapName} />
          ) : (
            mapRequired('Wybierz mapę, aby zobaczyć statystyki z analizowanych demek.')
          ))}
      </div>

      {isPickingMap && (
        <Sheet title="Wybierz mapę" onClose={() => setIsPickingMap(false)}>
          <MapGrid value={mapName} onSelect={selectMap} allowAll />
        </Sheet>
      )}
    </div>
  )
}
