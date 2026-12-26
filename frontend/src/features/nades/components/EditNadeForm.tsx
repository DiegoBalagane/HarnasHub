import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { NadeEntry } from '../../../services/nadesApi'
import { useUpdateNade } from '../hooks/useNades'
import type { NadeFormValues } from '../nadeForm'
import { NadeFields } from './NadeFields'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface EditNadeFormProps {
  nade: NadeEntry
  /** Called after saving. */
  onDone: () => void
}

/** Edits everything but the map; entries without a side may stay without one. */
export function EditNadeForm({ nade, onDone }: EditNadeFormProps) {
  const [values, setValues] = useState<NadeFormValues>({
    type: nade.type,
    side: nade.side ?? '',
    title: nade.title,
    description: nade.description ?? '',
    youtubeUrl: nade.youtubeUrl ?? '',
  })
  const updateNade = useUpdateNade()
  useUnsavedWork(
    values.type !== nade.type ||
      values.side !== (nade.side ?? '') ||
      values.title !== nade.title ||
      values.description !== (nade.description ?? '') ||
      values.youtubeUrl !== (nade.youtubeUrl ?? ''),
  )

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    updateNade.mutate(
      {
        nadeId: nade.id,
        type: values.type,
        side: values.side || null,
        title: values.title,
        description: values.description || null,
        youtubeUrl: values.youtubeUrl || null,
      },
      { onSuccess: onDone },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <NadeFields values={values} onChange={(changes) => setValues({ ...values, ...changes })} />

      {updateNade.isError && <p className="text-sm text-danger-400">Nie udało się zapisać zmian.</p>}

      <Button type="submit" disabled={updateNade.isPending}>
        {updateNade.isPending ? 'Zapisywanie…' : 'Zapisz zmiany'}
      </Button>
    </form>
  )
}
