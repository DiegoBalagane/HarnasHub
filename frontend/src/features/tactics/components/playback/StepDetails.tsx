import { useState } from 'react'
import { Badge } from '../../../../components/ui/Badge'
import type { MapSide } from '../../../../services/mapStrategyApi'
import type { MapName } from '../../../../services/nadesApi'
import type { TacticPlayer, TacticPoint, TacticStep, TacticThrow } from '../../../../services/tacticsApi'
import { sideStyles } from '../../../map-strategy/labels'
import { HowToThrow } from '../../../nades/components/HowToThrow'
import { grenadeTypeColors, grenadeTypeLabels, grenadeTypeMarks } from '../../../nades/labels'
import { tacticPhaseLabels } from '../../labels'
import { formatRoundTime } from '../import/demoImport'

interface StepDetailsProps {
  mapName: MapName
  side: MapSide
  players: readonly TacticPlayer[]
  steps: readonly TacticStep[]
  stepIndex: number
  mySlots: readonly number[]
  selectedSlot: number | null
  onSelectSlot: (slot: number) => void
  /** Who plays a slot, by slot number. */
  playerNames?: ReadonlyMap<number, string>
  /** Extra line under a note, e.g. who it is for. */
  pointDetail?: (point: TacticPoint) => string | null
}

/** One grenade with its purpose and, for one taken from a demo, how to throw it. */
function ThrowRow({ mapName, grenade }: { mapName: MapName; grenade: TacticThrow }) {
  const [isOpen, setIsOpen] = useState(false)

  return (
    <li className="flex flex-col">
      <p className="flex items-start gap-2 text-sm">
        <span
          aria-hidden="true"
          className={`mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-[10px] font-bold text-surface-page ${grenadeTypeColors[grenade.type]}`}
        >
          {grenadeTypeMarks[grenade.type]}
        </span>
        <span className="min-w-0 break-words">
          {grenade.second !== null && `${formatRoundTime(grenade.second)} `}
          {grenadeTypeLabels[grenade.type]}
          {grenade.purpose && `: ${grenade.purpose}`}
        </span>
      </p>
      {grenade.lineup && (
        <div className="pl-7">
          <button
            type="button"
            aria-expanded={isOpen}
            onClick={() => setIsOpen(!isOpen)}
            className="min-h-11 text-sm text-primary-400 underline lg:min-h-9"
          >
            Jak rzucić
          </button>
          {isOpen && (
            <HowToThrow
              mapName={mapName}
              type={grenade.type}
              lineup={grenade.lineup}
              from={
                grenade.throwX === null || grenade.throwY === null
                  ? null
                  : { x: grenade.throwX, y: grenade.throwY }
              }
              second={grenade.second}
            />
          )}
        </div>
      )}
    </li>
  )
}

/** What happens in a step: its description and who does what; the signed-in player comes first. */
export function StepDetails({
  mapName,
  side,
  players,
  steps,
  stepIndex,
  mySlots,
  selectedSlot,
  onSelectSlot,
  playerNames,
  pointDetail,
}: StepDetailsProps) {
  const step = steps[stepIndex]
  const ordered = [...players].sort(
    (a, b) => Number(mySlots.includes(b.slot)) - Number(mySlots.includes(a.slot)) || a.slot - b.slot,
  )
  const unassigned = step.throws.filter((grenade) => grenade.slot === null)

  return (
    <div className="flex flex-col gap-3">
      <div>
        <p className="text-xs text-text-muted">
          {stepIndex + 1} z {steps.length}
          {step.second !== null && ` · ${formatRoundTime(step.second)}`} · {tacticPhaseLabels[step.phase]}
        </p>
        <h3 className="text-lg font-semibold break-words">{step.title}</h3>
        {step.description && <p className="text-sm break-words text-text-muted">{step.description}</p>}
      </div>

      {ordered.length > 0 && (
        <div>
          <h4 className="mb-1 text-xs font-medium text-text-subtle uppercase">Kto co robi</h4>
          <ul className="flex flex-col gap-2">
            {ordered.map((player) => {
              const isMine = mySlots.includes(player.slot)
              const position = step.positions.find((candidate) => candidate.slot === player.slot)
              const throws = step.throws.filter((grenade) => grenade.slot === player.slot)
              const name = playerNames?.get(player.slot)
              const showTask = player.task && (stepIndex === 0 || isMine || selectedSlot === player.slot)

              return (
                <li
                  key={player.slot}
                  className={`rounded-lg p-2 ${isMine ? 'bg-primary-500/10 ring-1 ring-primary-500' : 'bg-surface-card'}`}
                >
                  <button
                    type="button"
                    aria-pressed={selectedSlot === player.slot}
                    onClick={() => onSelectSlot(player.slot)}
                    className="flex min-h-11 w-full items-center gap-2 text-left lg:min-h-9"
                  >
                    <span
                      className={`flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-bold text-surface-page ${sideStyles[side].badge}`}
                    >
                      {player.slot}
                    </span>
                    <span className="min-w-0 text-sm font-medium break-words">
                      {player.label}
                      {name && name !== player.label && (
                        <span className="font-normal text-text-muted"> · {name}</span>
                      )}
                    </span>
                    {isMine && <Badge tone="warning">Ty</Badge>}
                    {position?.isRotation && <Badge tone="info">Rotacja</Badge>}
                  </button>
                  {showTask && <p className="text-sm break-words text-text-muted">{player.task}</p>}
                  {position?.note && <p className="text-sm break-words">{position.note}</p>}
                  {!position && step.positions.length > 0 && (
                    <p className="text-xs text-text-subtle">Nie ma go na mapie w tym momencie.</p>
                  )}
                  {throws.length > 0 && (
                    <ul className="mt-1 flex flex-col gap-1">
                      {throws.map((grenade, index) => (
                        <ThrowRow key={`${stepIndex}:${index}`} mapName={mapName} grenade={grenade} />
                      ))}
                    </ul>
                  )}
                </li>
              )
            })}
          </ul>
        </div>
      )}

      {unassigned.length > 0 && (
        <div>
          <h4 className="mb-1 text-xs font-medium text-text-subtle uppercase">
            Rzuty bez przypisanego gracza
          </h4>
          <ul className="flex flex-col gap-1">
            {unassigned.map((grenade, index) => (
              <ThrowRow key={`${stepIndex}:${index}`} mapName={mapName} grenade={grenade} />
            ))}
          </ul>
        </div>
      )}

      {step.points.length > 0 && (
        <div>
          <h4 className="mb-1 text-xs font-medium text-text-subtle uppercase">Notatki na radarze</h4>
          <ul className="flex flex-col gap-1">
            {step.points.map((point, index) => {
              const detail = pointDetail?.(point)
              return (
                <li key={index} className="rounded-lg bg-surface-card px-2 py-1 text-sm break-words">
                  <span className="font-medium">{index + 1}.</span> {point.description ?? 'Bez opisu'}
                  {detail && <span className="block text-xs text-text-subtle">{detail}</span>}
                </li>
              )
            })}
          </ul>
        </div>
      )}
    </div>
  )
}
