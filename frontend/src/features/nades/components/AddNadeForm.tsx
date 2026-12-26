import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Select } from '../../../components/ui/Input'
import type { MapName } from '../../../services/nadesApi'
import { useAddNade } from '../hooks/useNades'
import { mapNames } from '../labels'
import type { NadeFormValues } from '../nadeForm'
import { NadeFields } from './NadeFields'

const emptyValues: NadeFormValues = { type: 'Smoke', side: '', title: '', description: '', youtubeUrl: '' }

interface AddNadeFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
  /** Pre-selected map, e.g. the map picked on the Playbook page. */
  defaultMapName?: MapName
}

/** Form for any team member to add a nade lineup entry. */
export function AddNadeForm({ onDone, defaultMapName }: AddNadeFormProps) {
  const [mapName, setMapName] = useState<MapName>(defaultMapName ?? mapNames[0])
  const [values, setValues] = useState(emptyValues)
  const [isSideMissing, setIsSideMissing] = useState(false)
  const addNade = useAddNade()

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const { type, side, title, description, youtubeUrl } = values
    if (!side) {
      setIsSideMissing(true)
      return
    }
    addNade.mutate(
      {
        mapName,
        type,
        side,
        title,
        description: description || undefined,
        youtubeUrl: youtubeUrl || undefined,
      },
      {
        onSuccess: () => {
          setValues(emptyValues)
          onDone?.()
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <Select
        aria-label="Mapa"
        value={mapName}
        onChange={(event) => setMapName(event.target.value as MapName)}
      >
        {mapNames.map((map) => (
          <option key={map} value={map}>
            {map}
          </option>
        ))}
      </Select>

      <NadeFields values={values} onChange={(changes) => setValues({ ...values, ...changes })} />

      {isSideMissing && !values.side && (
        <p role="alert" className="text-sm text-danger-400">
          Wybierz stronę.
        </p>
      )}
      {addNade.isError && <p className="text-sm text-danger-400">Nie udało się dodać granatu.</p>}

      <Button type="submit" disabled={addNade.isPending}>
        {addNade.isPending ? 'Dodawanie…' : 'Dodaj granat'}
      </Button>
    </form>
  )
}
