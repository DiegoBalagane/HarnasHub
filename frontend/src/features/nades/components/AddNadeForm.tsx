import { useState } from 'react'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Select } from '../../../components/ui/Input'
import type { MapName } from '../../../services/nadesApi'
import { useAddNade } from '../hooks/useNades'
import { useNadeVideoUpload } from '../hooks/useNadeVideoUpload'
import { mapNames } from '../labels'
import type { NadeFormValues } from '../nadeForm'
import { noThrowPoints } from '../throwPoints'
import { NadeFields } from './NadeFields'
import { NadeVideoPicker } from './NadeVideoPicker'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

const emptyValues: NadeFormValues = {
  type: 'Smoke',
  side: '',
  title: '',
  description: '',
  youtubeUrl: '',
  points: noThrowPoints,
}

interface AddNadeFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
  /** Pre-selected map, e.g. the map picked on the Playbook page. */
  defaultMapName?: MapName
}

/** Form for any team member to add a nade lineup entry, with or without its own film. */
export function AddNadeForm({ onDone, defaultMapName }: AddNadeFormProps) {
  const [mapName, setMapName] = useState<MapName>(defaultMapName ?? mapNames[0])
  const [values, setValues] = useState(emptyValues)
  const [isSideMissing, setIsSideMissing] = useState(false)
  const [isPointMissing, setIsPointMissing] = useState(false)
  // Set once the entry exists, so that sending the film again does not add a second one.
  const [createdId, setCreatedId] = useState<string | null>(null)
  const addNade = useAddNade()
  const video = useNadeVideoUpload()
  const isWorking = addNade.isPending || video.stage !== 'idle'
  useUnsavedWork(JSON.stringify(values) !== JSON.stringify(emptyValues))
  useModalGuard({ isBusy: false, isDirty: isWorking || video.file !== null })

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const { type, side, title, description, youtubeUrl, points } = values
    const { from, to } = points
    if (!side) {
      setIsSideMissing(true)
      return
    }
    // The server takes both spots or neither.
    if (!from !== !to) {
      setIsPointMissing(true)
      return
    }

    // Compressed first: a recording that cannot be read leaves no half-made entry behind.
    const film = video.file ? await video.prepare() : null
    if (video.file && !film) return

    let nadeId = createdId
    if (!nadeId) {
      try {
        const created = await addNade.mutateAsync({
          mapName,
          type,
          side,
          title: title.trim() || undefined,
          description: description || undefined,
          youtubeUrl: youtubeUrl || undefined,
          ...(from && to && { throwX: from.x, throwY: from.y, landingX: to.x, landingY: to.y }),
        })
        nadeId = created.id
      } catch {
        // The mutation keeps the error, which is shown under the form.
        return
      }
      setCreatedId(nadeId)
    }

    if (film && !(await video.upload(nadeId, film))) return

    setValues(emptyValues)
    setCreatedId(null)
    video.setFile(null)
    onDone?.()
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <fieldset disabled={createdId !== null || isWorking} className="flex min-w-0 flex-col gap-3">
        <Field label="Mapa">
          {(control) => (
            <Select
              {...control}
              value={mapName}
              onChange={(event) => {
                setMapName(event.target.value as MapName)
                // Spots marked on one radar mean nothing on another.
                setValues({ ...values, points: noThrowPoints })
              }}
            >
              {mapNames.map((map) => (
                <option key={map} value={map}>
                  {map}
                </option>
              ))}
            </Select>
          )}
        </Field>

        <NadeFields
          mapName={mapName}
          values={values}
          onChange={(changes) => setValues({ ...values, ...changes })}
          disabled={createdId !== null || isWorking}
        />
      </fieldset>

      <NadeVideoPicker video={video} />

      {isSideMissing && !values.side && (
        <p role="alert" className="text-sm text-danger-400">
          Wybierz stronę.
        </p>
      )}
      {isPointMissing && !values.points.from !== !values.points.to && (
        <p role="alert" className="text-sm text-danger-400">
          Zaznacz oba punkty (skąd i dokąd) albo wyczyść mapę.
        </p>
      )}
      {addNade.isError && <p className="text-sm text-danger-400">Nie udało się dodać granatu.</p>}
      {createdId && !isWorking && (
        <p role="status" className="text-sm text-text-muted">
          Granat jest już dodany, ale film nie został wysłany.
        </p>
      )}

      <Button type="submit" disabled={isWorking}>
        {isWorking ? 'Dodawanie…' : createdId ? 'Ponów wysyłkę filmu' : 'Dodaj granat'}
      </Button>
      {createdId && !isWorking && (
        <Button variant="ghost" onClick={onDone}>
          Zakończ bez filmu
        </Button>
      )}
    </form>
  )
}
