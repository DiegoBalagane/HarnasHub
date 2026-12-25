import { useCallback, useState } from 'react'
import { Modal } from '../../../components/Modal'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { MapPoolMap } from '../../../services/mapPoolApi'
import type { MapName } from '../../../services/nadesApi'
import type { MatchCategory } from '../../../services/resultsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { matchCategories, matchCategoryLabels } from '../../results/labels'
import { useMapPool } from '../hooks/useMapPool'
import { MapPoolCard } from './MapPoolCard'
import { MapPoolEntryForm } from './MapPoolEntryForm'

interface MapPoolOverviewProps {
  /** When set, only this map's card is shown; otherwise the whole pool. */
  mapName?: MapName
}

const categoryOptions = [
  { id: '', label: 'Wszystkie mecze' },
  ...matchCategories.map((category) => ({ id: category, label: matchCategoryLabels[category] })),
] satisfies { id: MatchCategory | ''; label: string }[]

/** The team's map pool: each map's status (pick/playable/learning/ban) next to how the team actually does on it. */
export function MapPoolOverview({ mapName }: MapPoolOverviewProps) {
  const canManage = useIsCoachOrManager()
  const [category, setCategory] = useState<MatchCategory | ''>('')
  const [editing, setEditing] = useState<MapPoolMap | null>(null)
  const { data: maps, isLoading, isError } = useMapPool(category || undefined)
  const handleEdit = useCallback((map: MapPoolMap) => setEditing(map), [])
  const visibleMaps = mapName ? maps?.filter((map) => map.mapName === mapName) : maps

  return (
    <div className="flex w-full flex-col gap-4">
      <SegmentedControl
        label="Filtr typu meczu"
        options={categoryOptions}
        value={category}
        onChange={setCategory}
        className="self-start"
      />

      {isLoading && <SectionLoading label="Ładowanie puli map…" />}
      {isError && <SectionError message="Nie udało się pobrać puli map." />}

      <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {visibleMaps?.map((map) => (
          <MapPoolCard key={map.mapName} map={map} canManage={canManage} onEdit={handleEdit} />
        ))}
      </ul>

      {editing && (
        <Modal title={`${editing.mapName} — status w puli`} onClose={() => setEditing(null)}>
          <MapPoolEntryForm map={editing} onDone={() => setEditing(null)} />
        </Modal>
      )}
    </div>
  )
}
