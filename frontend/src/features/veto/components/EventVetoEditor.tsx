import { Select } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapName } from '../../../services/nadesApi'
import type { VetoAction, VetoActor, VetoStep, VetoStepInput } from '../../../services/vetoApi'
import { mapNames } from '../../nades/labels'
import { useSetEventVeto } from '../hooks/useVeto'
import { vetoActionLabels, vetoActions, vetoActorLabels, vetoActors } from '../labels'
import { vetoFormats, vetoTemplate } from '../templates'
import { IconButton } from '../../../components/ui/IconButton'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface EventVetoEditorProps {
  eventId: string
  initialSteps: VetoStep[]
  /** Called after a successful save — e.g. to close the hosting modal. */
  onDone: () => void
}

/** Coach/Manager editor for the veto of one event: an ordered list of "who / ban-pick-decider / map" rows, saved at once. */
export function EventVetoEditor({ eventId, initialSteps, onDone }: EventVetoEditorProps) {
  const [steps, setSteps] = useState<VetoStepInput[]>(() =>
    initialSteps.map(({ actor, action, mapName }) => ({ actor, action, mapName })),
  )
  const setEventVeto = useSetEventVeto()
  useUnsavedWork(
    JSON.stringify(steps) !==
      JSON.stringify(initialSteps.map(({ actor, action, mapName }) => ({ actor, action, mapName }))),
  )
  const unusedMaps = mapNames.filter((map) => !steps.some((step) => step.mapName === map))
  const hasDeciderBeforeEnd = steps.slice(0, -1).some((step) => step.action === 'Decider')

  function updateStep(index: number, patch: Partial<VetoStepInput>) {
    setSteps((current) => current.map((step, i) => (i === index ? { ...step, ...patch } : step)))
  }

  /** Picking a map another step holds swaps the two, so a full sequence can still be reordered. */
  function changeMap(index: number, mapName: MapName) {
    setSteps((current) =>
      current.map((step, i) => {
        if (i === index) return { ...step, mapName }
        return step.mapName === mapName ? { ...step, mapName: current[index].mapName } : step
      }),
    )
  }

  function addStep() {
    const previous = steps.at(-1)
    // Teams alternate, and the single map left once the rest are gone is the decider.
    const actor: VetoActor = previous?.actor === 'Us' ? 'Opponent' : 'Us'
    const action: VetoAction = unusedMaps.length === 1 ? 'Decider' : 'Ban'
    setSteps((current) => [...current, { actor, action, mapName: unusedMaps[0] }])
  }

  return (
    <div className="flex flex-col gap-3">
      {steps.length === 0 && (
        <>
          <p className="text-sm text-text-subtle">Brak kroków — wstaw szablon albo dodaj pierwszy ban.</p>
          <div className="flex gap-2">
            {vetoFormats.map((format) => (
              <Button
                key={format}
                variant="secondary"
                type="button"
                onClick={() => setSteps(vetoTemplate(format))}
              >
                {format}
              </Button>
            ))}
          </div>
        </>
      )}

      <ol className="flex flex-col gap-2">
        {steps.map((step, index) => (
          <li key={index} className="grid grid-cols-[1.25rem_2fr_3fr_auto] items-center gap-2">
            <span className="w-5 text-right text-sm tabular-nums text-text-subtle">{index + 1}.</span>
            <Select
              aria-label="Kto"
              value={step.actor}
              onChange={(event) => updateStep(index, { actor: event.target.value as VetoActor })}
            >
              {vetoActors.map((actor) => (
                <option key={actor} value={actor}>
                  {vetoActorLabels[actor]}
                </option>
              ))}
            </Select>
            <Select
              aria-label="Akcja"
              value={step.action}
              onChange={(event) => updateStep(index, { action: event.target.value as VetoAction })}
            >
              {vetoActions.map((action) => (
                <option key={action} value={action}>
                  {vetoActionLabels[action]}
                </option>
              ))}
            </Select>
            <Select
              className="col-start-2 col-span-2"
              aria-label="Mapa"
              value={step.mapName}
              onChange={(event) => changeMap(index, event.target.value as MapName)}
            >
              {mapNames.map((map) => (
                <option key={map} value={map}>
                  {map}
                </option>
              ))}
            </Select>
            <IconButton
              icon="close"
              label="Usuń krok"
              onClick={() => setSteps((current) => current.filter((_, i) => i !== index))}
            />
          </li>
        ))}
      </ol>

      {unusedMaps.length > 0 && (
        <Button variant="secondary" type="button" onClick={addStep}>
          + Dodaj krok
        </Button>
      )}

      {hasDeciderBeforeEnd && (
        <p className="text-sm text-warning-400">Mapa decydująca może być tylko ostatnim krokiem.</p>
      )}
      {setEventVeto.isError && <p className="text-sm text-danger-400">Nie udało się zapisać veto.</p>}

      <Button
        type="button"
        disabled={setEventVeto.isPending || hasDeciderBeforeEnd}
        onClick={() => setEventVeto.mutate({ eventId, steps }, { onSuccess: onDone })}
      >
        {setEventVeto.isPending ? 'Zapisywanie…' : 'Zapisz veto'}
      </Button>
    </div>
  )
}
