import { Input, Select, Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { useAddNade } from '../hooks/useNades'
import { grenadeTypeLabels, grenadeTypes, mapNames } from '../labels'

interface AddNadeFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
  /** Pre-selected map, e.g. the map picked on the Playbook page. */
  defaultMapName?: MapName
}

/** Form for any team member to add a nade lineup entry. */
export function AddNadeForm({ onDone, defaultMapName }: AddNadeFormProps) {
  const [mapName, setMapName] = useState<MapName>(defaultMapName ?? mapNames[0])
  const [type, setType] = useState<GrenadeType>('Smoke')
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [youtubeUrl, setYoutubeUrl] = useState('')
  const addNade = useAddNade()

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    addNade.mutate(
      { mapName, type, title, description: description || undefined, youtubeUrl: youtubeUrl || undefined },
      {
        onSuccess: () => {
          setTitle('')
          setDescription('')
          setYoutubeUrl('')
          onDone?.()
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <div className="grid gap-3 sm:grid-cols-2">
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

        <Select
          aria-label="Typ granatu"
          value={type}
          onChange={(event) => setType(event.target.value as GrenadeType)}
        >
          {grenadeTypes.map((grenadeType) => (
            <option key={grenadeType} value={grenadeType}>
              {grenadeTypeLabels[grenadeType]}
            </option>
          ))}
        </Select>

        <Input
          aria-label="Nazwa pozycji (np. Mid smoke z T spawn)"
          required
          placeholder="Nazwa pozycji (np. Mid smoke z T spawn)"
          value={title}
          onChange={(event) => setTitle(event.target.value)}
        />
      </div>

      <Input
        aria-label="Link do YouTube (opcjonalnie)"
        placeholder="Link do YouTube (opcjonalnie)"
        value={youtubeUrl}
        onChange={(event) => setYoutubeUrl(event.target.value)}
      />

      <Textarea
        aria-label="Opis pozycji (opcjonalnie)"
        placeholder="Opis pozycji (opcjonalnie)"
        value={description}
        onChange={(event) => setDescription(event.target.value)}
      />

      {addNade.isError && <p className="text-sm text-danger-400">Nie udało się dodać granatu.</p>}

      <Button type="submit" disabled={addNade.isPending}>
        {addNade.isPending ? 'Dodawanie…' : 'Dodaj granat'}
      </Button>
    </form>
  )
}
