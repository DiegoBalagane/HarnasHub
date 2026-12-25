import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select, Textarea } from '../../../components/ui/Input'
import type { EconomyType } from '../../../services/tacticsApi'
import { economyLabels, economyTypes } from '../labels'

/** The editable text fields of a tactic. */
export interface TacticDetails {
  name: string
  economy: EconomyType
  note: string
}

interface TacticDetailsFormProps {
  value: TacticDetails
  onChange: (value: TacticDetails) => void
  onSave: () => void
  onDelete: () => void
  isSaving: boolean
  isDeleting: boolean
  hasSaveError: boolean
}

/** Name, economy and note of a tactic with the save and delete actions. */
export function TacticDetailsForm({
  value,
  onChange,
  onSave,
  onDelete,
  isSaving,
  isDeleting,
  hasSaveError,
}: TacticDetailsFormProps) {
  return (
    <div className="flex flex-col gap-3 rounded-xl bg-surface-card p-4">
      <div className="grid gap-3 sm:grid-cols-[1fr_14rem]">
        <Field label="Nazwa taktyki">
          {(control) => (
            <Input
              {...control}
              value={value.name}
              onChange={(event) => onChange({ ...value, name: event.target.value })}
            />
          )}
        </Field>
        <Field label="Ekonomia">
          {(control) => (
            <Select
              {...control}
              value={value.economy}
              onChange={(event) => onChange({ ...value, economy: event.target.value as EconomyType })}
            >
              {economyTypes.map((type) => (
                <option key={type} value={type}>
                  {economyLabels[type]}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>
      <Field label="Notatka ogólna (opcjonalnie)">
        {(control) => (
          <Textarea
            {...control}
            value={value.note}
            onChange={(event) => onChange({ ...value, note: event.target.value })}
          />
        )}
      </Field>

      {hasSaveError && <p className="text-sm text-danger-400">Nie udało się zapisać taktyki.</p>}

      <div className="flex flex-wrap gap-2">
        <Button isLoading={isSaving} disabled={value.name.trim() === ''} onClick={onSave}>
          Zapisz
        </Button>
        <Button variant="ghost" disabled={isDeleting} onClick={onDelete}>
          Usuń taktykę
        </Button>
      </div>
    </div>
  )
}
