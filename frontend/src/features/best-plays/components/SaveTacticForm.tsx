import { useState, type FormEvent } from 'react'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import type { BestTactic } from '../../../services/bestPlaysApi'
import type { EconomyType } from '../../../services/tacticsApi'
import { economyLabels, economyTypes } from '../../tactics/labels'

/** Props of {@link SaveTacticForm}. */
interface SaveTacticFormProps {
  tactic: BestTactic
  isSaving: boolean
  error: string | null
  onSave: (name: string, economy: EconomyType) => void
}

/** Lets the coach correct the name and economy before the tactic is saved. */
export function SaveTacticForm({ tactic, isSaving, error, onSave }: SaveTacticFormProps) {
  const [name, setName] = useState(tactic.name)
  const [economy, setEconomy] = useState<EconomyType>(tactic.economy)
  useModalGuard({ isBusy: isSaving, isDirty: false })

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    onSave(name.trim(), economy)
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <Field label="Nazwa taktyki">
        {(control) => (
          <Input
            {...control}
            required
            maxLength={100}
            value={name}
            onChange={(event) => setName(event.target.value)}
          />
        )}
      </Field>
      <Field label="Ekonomia">
        {(control) => (
          <Select
            {...control}
            value={economy}
            onChange={(event) => setEconomy(event.target.value as EconomyType)}
          >
            {economyTypes.map((type) => (
              <option key={type} value={type}>
                {economyLabels[type]}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <p className="text-sm text-text-muted">Granaty trafią też do biblioteki.</p>
      {error && (
        <p role="alert" className="text-sm text-danger-400">
          {error}
        </p>
      )}
      <Button type="submit" isLoading={isSaving} disabled={name.trim() === ''}>
        Zapisz taktykę
      </Button>
    </form>
  )
}
