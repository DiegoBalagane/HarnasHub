import { Button } from '../../../../components/ui/Button'
import { Input, Textarea } from '../../../../components/ui/Input'
import type { MapSide } from '../../../../services/mapStrategyApi'
import { sideStyles } from '../../../map-strategy/labels'
import { AssigneeSelect } from './AssigneeSelect'
import { removePosition, updatePlayer, updatePosition, type TacticDraft } from './draft'
import type { RadarTool } from './radarTool'

interface PlayersEditorProps {
  side: MapSide
  draft: TacticDraft
  stepIndex: number
  onChange: (draft: TacticDraft) => void
  onToolChange: (tool: RadarTool) => void
}

/** The five players: who they are in the whole tactic, and what they do in the edited step. */
export function PlayersEditor({ side, draft, stepIndex, onChange, onToolChange }: PlayersEditorProps) {
  const step = draft.steps[stepIndex]

  return (
    <section aria-label="Gracze" className="flex flex-col gap-2">
      <h3 className="text-sm font-semibold">Gracze</h3>
      {draft.players.map((player) => {
        const position = step.positions.find((candidate) => candidate.slot === player.slot)
        const change = (changes: Parameters<typeof updatePlayer>[2]) =>
          onChange(updatePlayer(draft, player.slot, changes))

        return (
          <div key={player.slot} className="flex flex-col gap-2 rounded-lg bg-surface-card p-2">
            <div className="flex items-center gap-2">
              <span
                className={`flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-bold text-surface-page ${sideStyles[side].badge}`}
              >
                {player.slot}
              </span>
              <Input
                aria-label={`Nazwa gracza ${player.slot}`}
                maxLength={40}
                placeholder={`Gracz ${player.slot}`}
                value={player.label}
                onChange={(event) => change({ label: event.target.value })}
              />
              <AssigneeSelect label={`Kto gra jako gracz ${player.slot}`} value={player} onChange={change} />
            </div>

            {position ? (
              <>
                <Input
                  aria-label={`Co robi w tym momencie gracz ${player.slot}`}
                  maxLength={200}
                  placeholder="Co robi w tym momencie"
                  value={position.note ?? ''}
                  onChange={(event) =>
                    onChange(
                      updatePosition(draft, stepIndex, player.slot, { note: event.target.value || null }),
                    )
                  }
                />
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <label className="flex min-h-9 items-center gap-2 text-sm text-text-muted">
                    <input
                      type="checkbox"
                      className="h-5 w-5 accent-primary-500"
                      checked={position.isRotation}
                      onChange={(event) =>
                        onChange(
                          updatePosition(draft, stepIndex, player.slot, { isRotation: event.target.checked }),
                        )
                      }
                    />
                    Rotacja
                  </label>
                  <Button
                    variant="ghost"
                    size="sm"
                    onClick={() => onChange(removePosition(draft, stepIndex, player.slot))}
                  >
                    Zdejmij z mapy
                  </Button>
                </div>
              </>
            ) : (
              <Button
                variant="secondary"
                size="sm"
                className="self-start"
                onClick={() => onToolChange({ kind: 'place', slot: player.slot })}
              >
                Ustaw na mapie
              </Button>
            )}

            <details>
              <summary className="flex min-h-9 cursor-pointer items-center text-xs text-text-muted">
                Zadanie w całej rundzie{player.task ? ' ✓' : ''}
              </summary>
              <Textarea
                aria-label={`Zadanie w całej rundzie gracza ${player.slot}`}
                maxLength={300}
                rows={2}
                value={player.task ?? ''}
                onChange={(event) => change({ task: event.target.value || null })}
              />
            </details>
          </div>
        )
      })}
    </section>
  )
}
