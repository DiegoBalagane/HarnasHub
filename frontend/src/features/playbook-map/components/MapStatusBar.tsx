import { useState } from 'react'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import { Icon } from '../../../components/ui/Icon'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { MapPoolEntryForm } from '../../map-pool/components/MapPoolEntryForm'
import { useMapPool } from '../../map-pool/hooks/useMapPool'
import { mapPoolStatusClasses, mapPoolStatusLabels } from '../../map-pool/labels'
import { RecordBadge } from '../../opponents/components/RecordBadge'

/** The map's place in the pool, the record on it and the coach's remark, kept to a line or two. */
export function MapStatusBar({ mapName }: { mapName: MapName }) {
  const canManage = useIsCoachOrManager()
  const { data: maps } = useMapPool()
  const [isEditing, setIsEditing] = useState(false)
  const map = maps?.find((candidate) => candidate.mapName === mapName)

  if (!map) return null

  return (
    <div className="flex w-full max-w-2xl flex-wrap items-center gap-x-3 gap-y-1">
      <span
        className={`rounded-full border px-2 py-0.5 text-xs ${
          map.status ? mapPoolStatusClasses[map.status] : 'border-surface-border text-text-muted'
        }`}
      >
        {map.status ? mapPoolStatusLabels[map.status] : 'Nieustalony'}
      </span>
      <RecordBadge wins={map.wins} losses={map.losses} draws={map.draws} />
      {map.note && <span className="min-w-0 text-sm break-words text-text-muted">{map.note}</span>}
      {canManage && (
        <Button variant="ghost" className="ml-auto" onClick={() => setIsEditing(true)}>
          <Icon name="edit" className="h-4 w-4" /> Status
        </Button>
      )}

      {isEditing && (
        <Modal title={`${map.mapName} — status w puli`} onClose={() => setIsEditing(false)}>
          <MapPoolEntryForm map={map} onDone={() => setIsEditing(false)} />
        </Modal>
      )}
    </div>
  )
}
