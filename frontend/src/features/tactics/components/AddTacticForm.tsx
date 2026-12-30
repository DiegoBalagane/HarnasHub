import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { Input, Select, Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import type { EconomyType } from '../../../services/tacticsApi'
import { mapNames } from '../../nades/labels'
import { mapSideLabels, mapSides } from '../../map-strategy/labels'
import { useCreateTactic } from '../hooks/useTactics'
import { economyLabels, economyTypes } from '../labels'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface AddTacticFormProps {
  onCreated: (tacticId: string) => void
  /** Pre-selected map, e.g. the map picked on the Playbook page. */
  defaultMapName?: MapName
}

/** Coach/Manager form for starting a new tactic with five players and one empty moment, filled in the editor. */
export function AddTacticForm({ onCreated, defaultMapName }: AddTacticFormProps) {
  const [mapName, setMapName] = useState<MapName>(defaultMapName ?? mapNames[0])
  const [side, setSide] = useState<MapSide>(mapSides[0])
  const [economy, setEconomy] = useState<EconomyType>(economyTypes[0])
  const [name, setName] = useState('')
  const [note, setNote] = useState('')
  const createTactic = useCreateTactic()
  useUnsavedWork(name !== '' || note !== '')

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    createTactic.mutate(
      { mapName, side, name, economy, note: note || undefined },
      {
        onSuccess: (tactic) => {
          setName('')
          setNote('')
          onCreated(tactic.id)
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

        <SegmentedControl
          label="Strona"
          options={mapSides.map((option) => ({ id: option, label: mapSideLabels[option] }))}
          value={side}
          onChange={setSide}
        />

        <Select
          aria-label="Ekonomia"
          value={economy}
          onChange={(event) => setEconomy(event.target.value as EconomyType)}
        >
          {economyTypes.map((type) => (
            <option key={type} value={type}>
              {economyLabels[type]}
            </option>
          ))}
        </Select>

        <Input
          aria-label="Nazwa taktyki (np. Eco rush B)"
          required
          placeholder="Nazwa taktyki (np. Eco rush B)"
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
      </div>

      <Textarea
        aria-label="Notatka ogólna (opcjonalnie)"
        placeholder="Notatka ogólna (opcjonalnie)"
        value={note}
        onChange={(event) => setNote(event.target.value)}
      />

      {createTactic.isError && <p className="text-sm text-danger-400">Nie udało się utworzyć taktyki.</p>}

      <Button type="submit" disabled={createTactic.isPending}>
        {createTactic.isPending ? 'Tworzenie…' : 'Utwórz i edytuj'}
      </Button>
    </form>
  )
}
