import { Button } from '../../../../components/ui/Button'
import { Field } from '../../../../components/ui/Field'
import { Input, Select, Textarea } from '../../../../components/ui/Input'
import type { TacticPhase } from '../../../../services/tacticsApi'
import { tacticPhaseLabels } from '../../labels'
import { updateStep, type TacticDraft } from './draft'
import type { RadarTool } from './radarTool'
import { RoundTimeField } from './RoundTimeField'

interface StepEditorProps {
  draft: TacticDraft
  stepIndex: number
  onChange: (draft: TacticDraft) => void
  onToolChange: (tool: RadarTool) => void
}

/** Phase, time, title, description and the bomb of the edited step. */
export function StepEditor({ draft, stepIndex, onChange, onToolChange }: StepEditorProps) {
  const step = draft.steps[stepIndex]
  const change = (changes: Parameters<typeof updateStep>[2]) =>
    onChange(updateStep(draft, stepIndex, changes))

  function changePhase(phase: TacticPhase) {
    // A title that only repeats the phase follows it.
    const followsPhase = step.title.trim() === '' || step.title === tacticPhaseLabels[step.phase]
    const isDefault = /^Moment \d+$/.test(step.title)
    change({ phase, ...(followsPhase || isDefault ? { title: tacticPhaseLabels[phase] } : {}) })
  }

  return (
    <section aria-label="Moment" className="flex flex-col gap-2">
      <div className="grid grid-cols-[1fr_7rem] gap-2">
        <Field label="Faza">
          {(control) => (
            <Select
              {...control}
              value={step.phase}
              onChange={(event) => changePhase(event.target.value as TacticPhase)}
            >
              {Object.entries(tacticPhaseLabels).map(([phase, label]) => (
                <option key={phase} value={phase}>
                  {label}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <RoundTimeField label="Czas rundy" value={step.second} onChange={(second) => change({ second })} />
      </div>
      <Field label="Tytuł momentu">
        {(control) => (
          <Input
            {...control}
            maxLength={80}
            value={step.title}
            onChange={(event) => change({ title: event.target.value })}
          />
        )}
      </Field>
      <Field label="Opis momentu">
        {(control) => (
          <Textarea
            {...control}
            maxLength={500}
            rows={2}
            value={step.description ?? ''}
            onChange={(event) => change({ description: event.target.value || null })}
          />
        )}
      </Field>
      <Button
        variant="ghost"
        size="sm"
        className="self-start"
        onClick={() =>
          step.bombX === null ? onToolChange({ kind: 'bomb' }) : change({ bombX: null, bombY: null })
        }
      >
        {step.bombX === null ? 'Zaznacz bombę na mapie' : 'Usuń bombę z mapy'}
      </Button>
    </section>
  )
}
