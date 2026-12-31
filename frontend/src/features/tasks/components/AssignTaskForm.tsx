import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { DatePicker } from '../../../components/ui/DateTimePicker'
import { Field } from '../../../components/ui/Field'
import { Input, Select, Textarea } from '../../../components/ui/Input'
import { Checkbox } from '../../../components/ui/Toggle'
import { TASK_LIMITS } from '../../../constants'
import { ApiError } from '../../../services/apiClient'
import { useMaterials } from '../../materials/hooks/useMaterials'
import { useRoster } from '../../roster/hooks/useRoster'
import { playsMatches } from '../../roster/labels'
import { useAssignTask } from '../hooks/useTasks'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface AssignTaskFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
  /** Text the form starts with, e.g. taken from a match insight. */
  initialTitle?: string
  initialDescription?: string
}

/** Coach/Manager-only form for assigning a task to one or several players at once, optionally attaching a material to review. */
export function AssignTaskForm({ onDone, initialTitle = '', initialDescription = '' }: AssignTaskFormProps) {
  const { data: roster } = useRoster()
  const { data: materials } = useMaterials()
  const [title, setTitle] = useState(initialTitle.slice(0, TASK_LIMITS.titleMaxLength))
  const [description, setDescription] = useState(initialDescription)
  const [assignedToUserIds, setAssignedToUserIds] = useState<string[]>([])
  const [trainingMaterialId, setTrainingMaterialId] = useState('')
  const [dueAtUtc, setDueAtUtc] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState<string | null>(null)
  const assignTask = useAssignTask()
  useUnsavedWork(
    title !== initialTitle.slice(0, TASK_LIMITS.titleMaxLength) ||
      description !== initialDescription ||
      assignedToUserIds.length > 0 ||
      trainingMaterialId !== '' ||
      dueAtUtc !== '' ||
      isSubmitting,
  )

  function toggleAssignee(userId: string) {
    setAssignedToUserIds((current) =>
      current.includes(userId) ? current.filter((id) => id !== userId) : [...current, userId],
    )
  }

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    setSubmitError(null)
    setIsSubmitting(true)

    try {
      await Promise.all(
        assignedToUserIds.map((assignedToUserId) =>
          assignTask.mutateAsync({
            title,
            description: description || undefined,
            assignedToUserId,
            trainingMaterialId: trainingMaterialId || undefined,
            dueAtUtc: dueAtUtc ? new Date(dueAtUtc).toISOString() : undefined,
          }),
        ),
      )
      setTitle('')
      setDescription('')
      setAssignedToUserIds([])
      setTrainingMaterialId('')
      setDueAtUtc('')
      onDone?.()
    } catch (error) {
      setSubmitError(error instanceof ApiError ? error.message : 'Nie udało się przydzielić zadania.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full max-w-xl flex-col gap-3">
      <Field label="Tytuł zadania">
        {(control) => (
          <Input
            {...control}
            required
            maxLength={TASK_LIMITS.titleMaxLength}
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />
        )}
      </Field>

      <fieldset>
        <legend className="text-sm font-medium">Zawodnicy (można zaznaczyć kilku)</legend>
        <div className="max-h-48 overflow-y-auto rounded-lg bg-surface-raised px-2">
          {roster?.filter(playsMatches).map((member) => (
            <Checkbox
              key={member.id}
              label={member.inGameNickname ?? member.displayName}
              checked={assignedToUserIds.includes(member.id)}
              onChange={() => toggleAssignee(member.id)}
            />
          ))}
        </div>
      </fieldset>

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
      <div className="flex flex-col gap-1">
        <span aria-hidden className="text-sm font-medium">
          Termin (opcjonalnie)
        </span>
        <DatePicker
          label="Termin"
          placeholder="Brak terminu"
          clearable
          value={dueAtUtc}
          onChange={setDueAtUtc}
        />
      </div>

      {submitError && (
        <p role="alert" className="text-sm text-danger-400">
          {submitError}
        </p>
      )}

      <Button type="submit" isLoading={isSubmitting} disabled={assignedToUserIds.length === 0}>
        {assignedToUserIds.length > 1
          ? `Przydziel zadanie (${assignedToUserIds.length} graczy)`
          : 'Przydziel zadanie'}
      </Button>
    </form>
  )
}
