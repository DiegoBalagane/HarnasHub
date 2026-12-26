import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { DatePicker } from '../../../components/ui/DateTimePicker'
import { Field } from '../../../components/ui/Field'
import { Input, Select, Textarea } from '../../../components/ui/Input'
import type { TeamTaskWithAssignee } from '../../../services/tasksApi'
import { useMaterials } from '../../materials/hooks/useMaterials'
import { useUpdateTask } from '../hooks/useTasks'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface TaskEditRowProps {
  task: TeamTaskWithAssignee
  onDone: () => void
}

/** Inline form replacing one task row while its title, description, due date or material is edited. */
export function TaskEditRow({ task, onDone }: TaskEditRowProps) {
  const [title, setTitle] = useState(task.title)
  const [description, setDescription] = useState(task.description ?? '')
  const [dueAtUtc, setDueAtUtc] = useState(task.dueAtUtc ? task.dueAtUtc.slice(0, 10) : '')
  const [trainingMaterialId, setTrainingMaterialId] = useState(task.trainingMaterialId ?? '')
  const { data: materials } = useMaterials()
  const updateTask = useUpdateTask()
  useUnsavedWork(
    title !== task.title ||
      description !== (task.description ?? '') ||
      dueAtUtc !== (task.dueAtUtc ? task.dueAtUtc.slice(0, 10) : '') ||
      trainingMaterialId !== (task.trainingMaterialId ?? ''),
  )

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    updateTask.mutate(
      {
        taskId: task.id,
        payload: {
          title,
          description: description || null,
          dueAtUtc: dueAtUtc ? new Date(dueAtUtc).toISOString() : null,
          trainingMaterialId: trainingMaterialId || null,
        },
      },
      { onSuccess: onDone },
    )
  }

  return (
    <li className="rounded-lg bg-surface-raised p-3">
      <form onSubmit={handleSubmit} className="flex flex-col gap-3">
        <Field label="Tytuł">
          {(control) => (
            <Input {...control} required value={title} onChange={(e) => setTitle(e.target.value)} />
          )}
        </Field>
        <Field label="Opis (opcjonalnie)">
          {(control) => (
            <Textarea {...control} value={description} onChange={(e) => setDescription(e.target.value)} />
          )}
        </Field>
        <Field label="Materiał do obejrzenia">
          {(control) => (
            <Select
              {...control}
              value={trainingMaterialId}
              onChange={(e) => setTrainingMaterialId(e.target.value)}
            >
              <option value="">Bez materiału</option>
              {materials?.map((material) => (
                <option key={material.id} value={material.id}>
                  {material.title}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <DatePicker
          label="Termin"
          placeholder="Brak terminu"
          clearable
          value={dueAtUtc}
          onChange={setDueAtUtc}
        />

        {updateTask.isError && <p className="text-sm text-danger-400">Nie udało się zapisać zmian.</p>}

        <div className="flex gap-2">
          <Button type="submit" isLoading={updateTask.isPending}>
            Zapisz
          </Button>
          <Button variant="secondary" onClick={onDone}>
            Anuluj
          </Button>
        </div>
      </form>
    </li>
  )
}
