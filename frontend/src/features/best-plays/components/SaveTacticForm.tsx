import { useState, type FormEvent } from 'react'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import type { BestTactic } from '../../../services/bestPlaysApi'
import type { EconomyType } from '../../../services/tacticsApi'
import { AssigneeSelect } from '../../tactics/components/editor/AssigneeSelect'
import { economyLabels, economyTypes } from '../../tactics/labels'
import { defaultAssignees, type SaveTacticValues } from '../payloads'

/** Props of {@link SaveTacticForm}. */
interface SaveTacticFormProps {
  tactic: BestTactic
  isSaving: boolean
  error: string | null
  onSave: (values: SaveTacticValues) => void
}

/** Lets the coach correct the name and economy and say who plays what before the tactic is saved. */
export function SaveTacticForm({ tactic, isSaving, error, onSave }: SaveTacticFormProps) {
  const [name, setName] = useState(tactic.name)
  const [economy, setEconomy] = useState<EconomyType>(tactic.economy)
  const [assignees, setAssignees] = useState(() => defaultAssignees(tactic.players))
  const [addNades, setAddNades] = useState(true)
  const [isDirty, setIsDirty] = useState(false)
  useModalGuard({ isBusy: isSaving, isDirty })

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const players = tactic.players.map(({ suggestedRole: _suggested, ...player }, index) => ({
      ...player,
      ...assignees[index],
    }))
    onSave({ name: name.trim(), economy, players, addNades })
  }

  return (
    <form onSubmit={handleSubmit} onChange={() => setIsDirty(true)} className="flex flex-col gap-3">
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

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-1 text-sm font-medium">Kto gra</legend>
        {tactic.players.map((player, index) => (
          <div key={player.slot} className="grid grid-cols-[minmax(0,1fr)_minmax(0,1fr)] items-center gap-2">
            <span className="min-w-0 text-sm break-words">
              {player.slot}. {player.label}
            </span>
            <AssigneeSelect
              label={`Kto gra: ${player.label}`}
              value={assignees[index]}
              onChange={(assignee) =>
                setAssignees(assignees.map((current, i) => (i === index ? assignee : current)))
              }
            />
          </div>
        ))}
      </fieldset>

      <label className="flex min-h-11 items-center gap-3 text-sm">
        <input
          type="checkbox"
          className="h-5 w-5 shrink-0 accent-primary-500"
          checked={addNades}
          onChange={(event) => setAddNades(event.target.checked)}
        />
        Dodaj granaty do biblioteki
      </label>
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
