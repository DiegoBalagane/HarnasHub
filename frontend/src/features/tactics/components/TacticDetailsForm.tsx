import { Button } from '../../../components/ui/Button'
import { Input, Select } from '../../../components/ui/Input'
import type { EconomyType } from '../../../services/tacticsApi'
import { economyLabels, economyTypes } from '../labels'

/** The fields of a tactic shown in the editor's top bar. */
export interface TacticDetails {
  name: string
  economy: EconomyType
}

interface TacticDetailsFormProps {
  value: TacticDetails
  onChange: (changes: Partial<TacticDetails>) => void
  onSave: () => void
  onDelete: () => void
  isSaving: boolean
  isDeleting: boolean
  canSave: boolean
}

/** Name and economy of a tactic with the save and delete actions, in one row where it fits. */
export function TacticDetailsForm({
  value,
  onChange,
  onSave,
  onDelete,
  isSaving,
  isDeleting,
  canSave,
}: TacticDetailsFormProps) {
  return (
    <div className="flex min-w-0 flex-1 flex-wrap items-center gap-2">
      <Input
        aria-label="Nazwa taktyki"
        maxLength={100}
        className="flex-1 basis-48"
        value={value.name}
        onChange={(event) => onChange({ name: event.target.value })}
      />
      <Select
        aria-label="Ekonomia"
        className="!w-auto"
        value={value.economy}
        onChange={(event) => onChange({ economy: event.target.value as EconomyType })}
      >
        {economyTypes.map((type) => (
          <option key={type} value={type}>
            {economyLabels[type]}
          </option>
        ))}
      </Select>
      <Button isLoading={isSaving} disabled={!canSave} onClick={onSave}>
        Zapisz
      </Button>
      <Button variant="ghost" disabled={isDeleting} onClick={onDelete}>
        Usuń taktykę
      </Button>
    </div>
  )
}
