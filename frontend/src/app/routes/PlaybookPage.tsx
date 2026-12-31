import { useEffect, useState } from 'react'
import { Navigate, useSearchParams } from 'react-router-dom'
import { Button } from '../../components/ui/Button'
import { PageHeader } from '../../components/ui/PageHeader'
import { Sheet } from '../../components/ui/Sheet'
import { Tabs } from '../../components/ui/Tabs'
import { STORAGE_KEYS } from '../../constants'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { BestPlaysTab } from '../../features/best-plays/components/BestPlaysTab'
import { MapGrid } from '../../features/map-pool/components/MapGrid'
import { MapStatsTab } from '../../features/match-analysis/components/MapStatsTab'
import { MaterialsTab } from '../../features/materials/components/MaterialsTab'
import { NadesTab } from '../../features/nades/components/NadesTab'
import { nadeFilterParams } from '../../features/nades/hooks/useNadeFilters'
import { mapNames } from '../../features/nades/labels'
import { MapOverviewTab } from '../../features/playbook-map/components/MapOverviewTab'
import { TacticsTab } from '../../features/tactics/components/TacticsTab'
import type { MapName } from '../../services/nadesApi'
import { PlaybookActions } from './PlaybookActions'

/** Playbook tab ids, used as the `tab` query parameter (also targeted by the legacy route redirects). */
const playbookTabs = [
  { id: 'overview', label: 'Mapa' },
  { id: 'tactics', label: 'Taktyki' },
  { id: 'nades', label: 'Granaty' },
  { id: 'stats', label: 'Statystyki map' },
  { id: 'materials', label: 'Materiały' },
  { id: 'best', label: 'Z demek pro' },
] as const

type PlaybookTabId = (typeof playbookTabs)[number]['id']

const toMapName = (value: string | null) => mapNames.find((map) => map === value)

/** What an address without a `tab` still has to be told: the tab of the open item, or the map seen last when the
 * address says nothing at all. */
function missingParam(searchParams: URLSearchParams): [string, string] | null {
  if (searchParams.has('tab')) return null
  if (searchParams.has('board')) return ['tab', 'boards']
  if (searchParams.has('tactic')) return ['tab', 'tactics']
  if (searchParams.has('map')) return null
  const remembered = toMapName(localStorage.getItem(STORAGE_KEYS.playbookMap))
  return remembered ? ['map', remembered] : null
}

/** Everything strategic in one place: one map choice for all tabs; map, tab and the open item live in the URL. */
export function PlaybookPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [isPickingMap, setIsPickingMap] = useState(false)
  const mapName = toMapName(searchParams.get('map'))
  const canManage = useIsCoachOrManager()
  // The generator is staff-only; a player following a link lands on the default tab.
  const tabs = canManage ? playbookTabs : playbookTabs.filter((candidate) => candidate.id !== 'best')
  // `boards` is a view of the tactics tab with its own address. Unknown and retired ids (`positions`, `pool`) lead to
  // the map tab.
  const section: PlaybookTabId | 'boards' =
    searchParams.get('tab') === 'boards'
      ? 'boards'
      : (tabs.find((candidate) => candidate.id === searchParams.get('tab'))?.id ?? 'overview')
  const tab: PlaybookTabId = section === 'boards' ? 'tactics' : section

  useEffect(() => {
    if (mapName) localStorage.setItem(STORAGE_KEYS.playbookMap, mapName)
  }, [mapName])

  const missing = missingParam(searchParams)
  if (missing) {
    const next = new URLSearchParams(searchParams)
    next.set(...missing)
    return <Navigate to={{ search: next.toString() }} replace />
  }

  function selectMap(map: MapName | undefined) {
    const next = new URLSearchParams(searchParams)
    if (map) next.set('map', map)
    else {
      next.delete('map')
      localStorage.removeItem(STORAGE_KEYS.playbookMap)
    }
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
            <PlaybookActions tab={section} mapName={mapName} />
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
        {section === 'overview' && <MapOverviewTab mapName={mapName} onSelectMap={selectMap} />}
        {tab === 'tactics' && <TacticsTab mapName={mapName} showBoards={section === 'boards'} />}
        {section === 'nades' && <NadesTab mapName={mapName} onPickMap={selectMap} />}
        {section === 'best' &&
          (mapName ? (
            <BestPlaysTab key={mapName} mapName={mapName} />
          ) : (
            mapRequired('Wybierz mapę, aby wygenerować zagrania z demek.')
          ))}
        {section === 'materials' && <MaterialsTab />}
        {section === 'stats' &&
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
