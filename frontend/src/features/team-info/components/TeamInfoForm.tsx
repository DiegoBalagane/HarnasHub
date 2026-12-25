import { useState } from 'react'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select, Textarea } from '../../../components/ui/Input'
import { Checkbox } from '../../../components/ui/Toggle'
import type { TeamInfoEntry } from '../../../services/teamInfoApi'
import { classifyValue, defaultCategories, sortCategories } from '../entryValue'
import { useCreateTeamInfo, useUpdateTeamInfo } from '../hooks/useTeamInfo'

const NEW_CATEGORY = '__new__'

interface TeamInfoFormProps {
  /** The entry being edited; omitted when adding a new one. */
  entry?: TeamInfoEntry
  /** Categories already in use, offered next to the defaults. */
  existingCategories: string[]
  /** Called after a successful save — e.g. to close the hosting modal. */
  onDone: () => void
}

/** Coach/Manager form to add or edit an info entry: category (existing or new), title, value and the secret flag. */
export function TeamInfoForm({ entry, existingCategories, onDone }: TeamInfoFormProps) {
  const options = sortCategories([...new Set([...defaultCategories, ...existingCategories])])
  const [category, setCategory] = useState(entry?.category ?? options[0])
  const [newCategory, setNewCategory] = useState('')
  const [title, setTitle] = useState(entry?.title ?? '')
  const [value, setValue] = useState(entry?.value ?? '')
  const [isSecret, setIsSecret] = useState(entry?.isSecret ?? false)
  const create = useCreateTeamInfo()
  const update = useUpdateTeamInfo()
  const mutation = entry ? update : create
  const resolvedCategory = (category === NEW_CATEGORY ? newCategory : category).trim()

  const isDirty =
    title !== (entry?.title ?? '') ||
    value !== (entry?.value ?? '') ||
    isSecret !== (entry?.isSecret ?? false) ||
    resolvedCategory !== (entry?.category ?? options[0])
  useModalGuard({ isBusy: mutation.isPending, isDirty })

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const payload = { category: resolvedCategory, title: title.trim(), value: value.trim(), isSecret }
    if (entry) update.mutate({ id: entry.id, payload }, { onSuccess: onDone })
    else create.mutate(payload, { onSuccess: onDone })
  }

  const preview = classifyValue(value)

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <Field label="Kategoria">
        {(control) => (
          <Select {...control} value={category} onChange={(event) => setCategory(event.target.value)}>
            {options.map((option) => (
              <option key={option} value={option}>
                {option}
              </option>
            ))}
            <option value={NEW_CATEGORY}>+ Nowa kategoria…</option>
          </Select>
        )}
      </Field>

      {category === NEW_CATEGORY && (
        <Input
          required
          maxLength={50}
          aria-label="Nazwa nowej kategorii"
          placeholder="Nazwa nowej kategorii"
          value={newCategory}
          onChange={(event) => setNewCategory(event.target.value)}
        />
      )}

      <Field label="Tytuł">
        {(control) => (
          <Input
            {...control}
            required
            maxLength={100}
            placeholder="np. Serwer treningowy"
            value={title}
            onChange={(event) => setTitle(event.target.value)}
          />
        )}
      </Field>

      <Field
        label="Wartość"
        hint="Adres, link, fragment konfiguracji albo komenda: connect 1.2.3.4:27015; password hasło"
      >
        {(control) => (
          <Textarea
            {...control}
            required
            rows={4}
            maxLength={2000}
            value={value}
            onChange={(event) => setValue(event.target.value)}
            className="font-mono"
          />
        )}
      </Field>
      {preview.type === 'connect' && (
        <p className="text-sm text-success-400">Przy wpisie pojawi się przycisk „Połącz”.</p>
      )}

      <Checkbox
        label="Ukryj wartość (np. hasło) — odsłaniana przyciskiem „Pokaż”"
        checked={isSecret}
        onChange={(event) => setIsSecret(event.target.checked)}
      />

      {mutation.isError && <p className="text-sm text-danger-400">Nie udało się zapisać wpisu.</p>}

      <Button
        type="submit"
        className="self-start"
        isLoading={mutation.isPending}
        disabled={!resolvedCategory}
      >
        Zapisz
      </Button>
    </form>
  )
}
