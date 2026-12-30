import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { NadeEntry } from '../../../services/nadesApi'
import { useUpdateNade, useUpdateNadePosition } from '../hooks/useNades'
import type { NadeFormValues } from '../nadeForm'
import { sameThrowPoints, throwPointsOf } from '../throwPoints'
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
    points: throwPointsOf(nade),
  })
  const [isPointMissing, setIsPointMissing] = useState(false)
  const updateNade = useUpdateNade()
  const updatePosition = useUpdateNadePosition()
  const isSaving = updateNade.isPending || updatePosition.isPending
  const hasMoved = !sameThrowPoints(values.points, throwPointsOf(nade))
  useUnsavedWork(
    hasMoved ||
      values.type !== nade.type ||
      values.side !== (nade.side ?? '') ||
      values.title !== nade.title ||
      values.description !== (nade.description ?? '') ||
      values.youtubeUrl !== (nade.youtubeUrl ?? ''),
  )

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const { from, to } = values.points
    if (hasMoved && from && !to) {
      setIsPointMissing(true)
      return
    }

    try {
      await updateNade.mutateAsync({
        nadeId: nade.id,
        type: values.type,
        side: values.side || null,
        title: values.title,
        description: values.description || null,
        youtubeUrl: values.youtubeUrl || null,
      })
      // After the fields, so that an automatic name is rebuilt for the new spots.
      if (hasMoved) {
        await updatePosition.mutateAsync({
          nadeId: nade.id,
          x: to?.x ?? null,
          y: to?.y ?? null,
          throwX: from?.x,
          throwY: from?.y,
        })
      }
    } catch {
      // The mutations keep the error, which is shown under the form.
      return
    }
    onDone()
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <NadeFields
        mapName={nade.mapName}
        values={values}
        onChange={(changes) => setValues({ ...values, ...changes })}
        disabled={isSaving}
      />

      {isPointMissing && values.points.from && !values.points.to && (
        <p role="alert" className="text-sm text-danger-400">
          Zaznacz też, gdzie granat spada, albo wyczyść mapę.
        </p>
      )}
      {(updateNade.isError || updatePosition.isError) && (
        <p role="alert" className="text-sm text-danger-400">
          Nie udało się zapisać zmian.
        </p>
      )}

      <Button type="submit" disabled={isSaving}>
        {isSaving ? 'Zapisywanie…' : 'Zapisz zmiany'}
      </Button>
    </form>
  )
}
