import { Select } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import { useRoster } from '../../roster/hooks/useRoster'
import { useSetPlayerPosition } from '../hooks/useMapStrategy'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface AddPositionControlProps {
  mapName: MapName
  side: MapSide
  /** Ids already on the radar — those members are hidden from the picker. */
  placedUserIds: string[]
}

/** Coach/Manager picker that drops a new pin in the middle of the radar, ready to be dragged into place. */
export function AddPositionControl({ mapName, side, placedUserIds }: AddPositionControlProps) {
  const [userId, setUserId] = useState('')
  const { data: roster } = useRoster()
  const setPlayerPosition = useSetPlayerPosition()
  useUnsavedWork(userId !== '')

  const selectable = (roster ?? []).filter(
    (member) => member.rosterSlot === 'Main' && !placedUserIds.includes(member.id),
  )

  function handleAdd() {
    if (!userId) {
      return
    }

    setPlayerPosition.mutate(
      { mapName, side, userId, label: null, x: 0.5, y: 0.5, note: null },
      { onSuccess: () => setUserId('') },
    )
  }

  return (
    <div className="flex max-w-full min-w-0 flex-wrap items-center gap-2">
      <Select
        aria-label="Zawodnik"
        className="!w-auto"
        value={userId}
        onChange={(event) => setUserId(event.target.value)}
      >
        <option value="">Wybierz zawodnika…</option>
        {selectable.map((member) => (
          <option key={member.id} value={member.id}>
            {member.inGameNickname ?? member.displayName}
          </option>
        ))}
      </Select>

      <Button type="button" onClick={handleAdd} disabled={!userId || setPlayerPosition.isPending}>
        Dodaj pozycję
      </Button>

      {setPlayerPosition.isError && (
        <span className="text-xs text-danger-400">Nie udało się zapisać pozycji.</span>
      )}
    </div>
  )
}
