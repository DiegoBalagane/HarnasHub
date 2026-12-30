import { Button } from '../../../../components/ui/Button'
import { Select, Textarea } from '../../../../components/ui/Input'
import type { NadeEntry } from '../../../../services/nadesApi'
import { grenadeTypeLabels } from '../../../nades/labels'
import { AssigneeSelect } from './AssigneeSelect'
import {
  canAddThrow,
  MAX_POINTS,
  pointCount,
  pointToThrow,
  removePoint,
  updatePoint,
  type TacticDraft,
} from './draft'
import type { RadarTool } from './radarTool'

interface RadarNotesProps {
  draft: TacticDraft
  stepIndex: number
  onChange: (draft: TacticDraft) => void
  onToolChange: (tool: RadarTool) => void
  nades: readonly NadeEntry[] | undefined
}

/** The numbered notes of the edited step; folded away unless the step has some. */
export function RadarNotes({ draft, stepIndex, onChange, onToolChange, nades }: RadarNotesProps) {
  const step = draft.steps[stepIndex]

  return (
    <details key={step.key} open={step.points.length > 0 || undefined}>
      <summary className="flex min-h-11 cursor-pointer items-center text-sm font-semibold">
        Notatki na radarze ({step.points.length})
      </summary>
      <div className="flex flex-col gap-2">
        {step.points.map((point, index) => {
          const change = (changes: Parameters<typeof updatePoint>[3]) =>
            onChange(updatePoint(draft, stepIndex, point.key, changes))
          const nade = nades?.find((candidate) => candidate.id === point.nadeEntryId)

          return (
            <div key={point.key} className="flex flex-col gap-2 rounded-lg bg-surface-card p-2">
              <Textarea
                aria-label={`Treść notatki ${index + 1}`}
                maxLength={300}
                rows={2}
                placeholder={`Notatka ${index + 1}: co robić w tym miejscu`}
                value={point.description ?? ''}
                onChange={(event) => change({ description: event.target.value || null })}
              />
              <AssigneeSelect label={`Dla kogo notatka ${index + 1}`} value={point} onChange={change} />
              <Select
                aria-label={`Granat przy notatce ${index + 1}`}
                value={point.nadeEntryId ?? ''}
                onChange={(event) => change({ nadeEntryId: event.target.value || null })}
              >
                <option value="">Bez granatu z biblioteki</option>
                {nades?.map((item) => (
                  <option key={item.id} value={item.id}>
                    {grenadeTypeLabels[item.type]} — {item.title}
                  </option>
                ))}
              </Select>
              <div className="flex flex-wrap gap-2">
                {nade && nade.landingX !== null && canAddThrow(draft, stepIndex) && (
                  <Button
                    variant="secondary"
                    size="sm"
                    onClick={() => onChange(pointToThrow(draft, stepIndex, point.key, nade))}
                  >
                    Zamień na rzut
                  </Button>
                )}
                <Button
                  variant="ghost"
                  size="sm"
                  onClick={() => onChange(removePoint(draft, stepIndex, point.key))}
                >
                  Usuń notatkę
                </Button>
              </div>
            </div>
          )
        })}
        {pointCount(draft) < MAX_POINTS && (
          <Button
            variant="secondary"
            size="sm"
            className="self-start"
            onClick={() => onToolChange({ kind: 'point' })}
          >
            + Dodaj notatkę na mapie
          </Button>
        )}
      </div>
    </details>
  )
}
