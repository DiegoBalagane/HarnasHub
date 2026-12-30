import { Input, Select, Textarea } from '../../../../components/ui/Input'
import { Button } from '../../../../components/ui/Button'
import { useState } from 'react'
import { useModalGuard } from '../../../../components/ModalGuardContext'
import type { MapSide } from '../../../../services/mapStrategyApi'
import type { MapName } from '../../../../services/nadesApi'
import type { EconomyType, ImportedNadeInput } from '../../../../services/tacticsApi'
import { useImportTacticFromDemo } from '../../hooks/useDemoTacticImport'
import { economyLabels, economyTypes } from '../../labels'

interface DemoImportSaveFormProps {
  mapName: MapName
  side: MapSide
  roundNumber: number
  grenades: ImportedNadeInput[]
  onBack: () => void
  /** Called with the new tactic's id after a successful save. */
  onSaved: (tacticId: string) => void
}

/** Wizard last step: tactic name, economy, note and the "add to nade library" switch, then save. */
export function DemoImportSaveForm({
  mapName,
  side,
  roundNumber,
  grenades,
  onBack,
  onSaved,
}: DemoImportSaveFormProps) {
  const [name, setName] = useState(`${mapName} ${side} — runda ${roundNumber}`)
  const [economy, setEconomy] = useState<EconomyType>('FullBuy')
  const [note, setNote] = useState('')
  const [addToNadeLibrary, setAddToNadeLibrary] = useState(true)
  const importTactic = useImportTacticFromDemo()
  useModalGuard({ isBusy: importTactic.isPending, isDirty: false })

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    importTactic.mutate(
      { mapName, side, name, economy, note: note || null, grenades, addToNadeLibrary },
      { onSuccess: (tactic) => onSaved(tactic.id) },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <p className="text-sm text-text-muted">
        {mapName} · {side} · runda {roundNumber} · {grenades.length} granatów
      </p>
      <p className="text-sm text-text-muted">
        Powstanie taktyka z momentami według czasu rzutów. Rzucający zostaną graczami taktyki, resztę
        dopiszesz w edytorze.
      </p>

      <div className="flex flex-wrap gap-3">
        <Input
          aria-label="Nazwa taktyki"
          required
          maxLength={100}
          placeholder="Nazwa taktyki"
          value={name}
          onChange={(event) => setName(event.target.value)}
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
      </div>

      <Textarea
        aria-label="Notatka (opcjonalnie)"
        maxLength={500}
        placeholder="Notatka (opcjonalnie)"
        value={note}
        onChange={(event) => setNote(event.target.value)}
      />

      <label className="flex items-center gap-2 text-sm text-text-muted">
        <input
          type="checkbox"
          checked={addToNadeLibrary}
          onChange={(event) => setAddToNadeLibrary(event.target.checked)}
        />
        Dodaj granaty do biblioteki (istniejące w tym samym miejscu zostaną podlinkowane)
      </label>

      {importTactic.isError && (
        <p className="text-sm text-danger-400">
          {importTactic.error instanceof Error
            ? importTactic.error.message
            : 'Nie udało się zapisać taktyki.'}
        </p>
      )}

      <div className="flex gap-2">
        <Button variant="secondary" type="button" onClick={onBack}>
          Wstecz
        </Button>
        <Button type="submit" disabled={importTactic.isPending}>
          {importTactic.isPending ? 'Zapisywanie…' : 'Zapisz taktykę'}
        </Button>
      </div>
    </form>
  )
}
