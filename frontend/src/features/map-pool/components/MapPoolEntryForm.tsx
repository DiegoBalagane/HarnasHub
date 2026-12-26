import { Input, Select } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapPoolMap, MapPoolStatus } from '../../../services/mapPoolApi'
import { useSetMapPoolEntry } from '../hooks/useMapPool'
import { mapPoolStatusLabels, mapPoolStatuses } from '../labels'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface MapPoolEntryFormProps {
  map: MapPoolMap
  /** Called after a successful save — e.g. to close the hosting modal. */
  onDone: () => void
}

/** Coach/Manager form for a map's pool status and a short remark; an empty status clears the classification. */
export function MapPoolEntryForm({ map, onDone }: MapPoolEntryFormProps) {
  const [status, setStatus] = useState<MapPoolStatus | ''>(map.status ?? '')
  const [note, setNote] = useState(map.note ?? '')
  const setEntry = useSetMapPoolEntry()
  useUnsavedWork(status !== (map.status ?? '') || note !== (map.note ?? ''))

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    setEntry.mutate(
      { mapName: map.mapName, payload: { status: status || null, note: status ? note : undefined } },
      { onSuccess: onDone },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <Select
        aria-label="Status mapy"
        value={status}
        onChange={(event) => setStatus(event.target.value as MapPoolStatus | '')}
      >
        <option value="">Nieustalony</option>
        {mapPoolStatuses.map((option) => (
          <option key={option} value={option}>
            {mapPoolStatusLabels[option]}
          </option>
        ))}
      </Select>

      <Input
        aria-label="Krótka uwaga (opcjonalnie), np. „słaby CT, do dopracowania retake B”"
        maxLength={300}
        disabled={!status}
        placeholder="Krótka uwaga (opcjonalnie), np. „słaby CT, do dopracowania retake B”"
        value={note}
        onChange={(event) => setNote(event.target.value)}
      />

      {setEntry.isError && <p className="text-sm text-danger-400">Nie udało się zapisać statusu mapy.</p>}

      <Button type="submit" disabled={setEntry.isPending}>
        {setEntry.isPending ? 'Zapisywanie…' : 'Zapisz'}
      </Button>
    </form>
  )
}
