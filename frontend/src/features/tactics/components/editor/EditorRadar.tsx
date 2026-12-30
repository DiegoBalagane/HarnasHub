import { useRef, type KeyboardEvent, type MouseEvent, type PointerEvent, type ReactNode } from 'react'
import { Button } from '../../../../components/ui/Button'
import type { MapSide } from '../../../../services/mapStrategyApi'
import type { MapName } from '../../../../services/nadesApi'
import { toFraction, useRadarPinDrag } from '../../../map-strategy/hooks/useRadarPinDrag'
import { sideStyles } from '../../../map-strategy/labels'
import { ThrowRadar, type RadarThrow } from '../../../nades/components/ThrowRadar'
import { grenadeTypeColors, grenadeTypeLabels } from '../../../nades/labels'
import type { RadarPoint } from '../../../nades/throwPoints'
import { BombMark, PointMarks } from '../playback/RadarMarks'
import { RouteLines } from '../playback/RouteLines'
import { addPoint, addThrow, newThrow, setPosition, updateStep, updateThrow, type TacticDraft } from './draft'
import { toolInstruction, type RadarTool } from './radarTool'

interface EditorRadarProps {
  mapName: MapName
  side: MapSide
  draft: TacticDraft
  stepIndex: number
  onChange: (draft: TacticDraft) => void
  tool: RadarTool | null
  onToolChange: (tool: RadarTool | null) => void
  selectedThrow: string | null
  onSelectThrow: (key: string | null) => void
}

const arrowSteps: Record<string, [number, number]> = {
  ArrowLeft: [-0.01, 0],
  ArrowRight: [0.01, 0],
  ArrowUp: [0, -0.01],
  ArrowDown: [0, 0.01],
}

const clamp = (value: number) => Math.min(1, Math.max(0, value))
const place = (point: RadarPoint) => ({ left: `${point.x * 100}%`, top: `${point.y * 100}%` })

/** The radar of the step being edited: drag players and the ends of the selected throw, or use a tool. Players who are
 * not on the map wait under it. */
export function EditorRadar({
  mapName,
  side,
  draft,
  stepIndex,
  onChange,
  tool,
  onToolChange,
  selectedThrow,
  onSelectThrow,
}: EditorRadarProps) {
  const surfaceRef = useRef<HTMLDivElement>(null)
  const step = draft.steps[stepIndex]

  /** A drag id is "player:<slot>", or "from:<key>" / "to:<key>" of a throw. */
  function move(id: string, spot: RadarPoint) {
    const [kind, key] = id.split(':')
    if (kind === 'player') onChange(setPosition(draft, stepIndex, Number(key), spot))
    else if (kind === 'from') onChange(updateThrow(draft, stepIndex, key, { throwX: spot.x, throwY: spot.y }))
    else onChange(updateThrow(draft, stepIndex, key, { landX: spot.x, landY: spot.y }))
  }

  const drag = useRadarPinDrag(surfaceRef, {
    // A tap on a waiting player asks where to put them.
    onTap: (id) => {
      const [kind, key] = id.split(':')
      const slot = Number(key)
      if (kind === 'player' && !step.positions.some((position) => position.slot === slot))
        onToolChange({ kind: 'place', slot })
    },
    onDrop: (id, x, y, done) => {
      move(id, { x, y })
      done()
    },
  })

  /** A drag that ends off the radar, e.g. back on the waiting players, changes nothing. */
  function handlePointerUp(event: PointerEvent) {
    const rect = surfaceRef.current?.getBoundingClientRect()
    const isOutside =
      rect &&
      rect.width > 0 &&
      (event.clientX < rect.left ||
        event.clientX > rect.right ||
        event.clientY < rect.top ||
        event.clientY > rect.bottom)
    if (drag.draft?.moved && isOutside) drag.cancel()
    else drag.end()
  }

  function handleClick(event: MouseEvent<HTMLImageElement>) {
    if (!tool) return
    const spot = toFraction(event.currentTarget.getBoundingClientRect(), event.clientX, event.clientY)

    if (tool.kind === 'place') onChange(setPosition(draft, stepIndex, tool.slot, spot))
    else if (tool.kind === 'point') onChange(addPoint(draft, stepIndex, spot))
    else if (tool.kind === 'bomb') onChange(updateStep(draft, stepIndex, { bombX: spot.x, bombY: spot.y }))
    else if (tool.kind === 'throwFrom')
      onChange(updateThrow(draft, stepIndex, tool.key, { throwX: spot.x, throwY: spot.y }))
    else if (!tool.from) {
      onToolChange({ ...tool, from: spot })
      return
    } else {
      const grenade = newThrow({
        slot: tool.slot,
        type: tool.type,
        throwX: tool.from.x,
        throwY: tool.from.y,
        landX: spot.x,
        landY: spot.y,
      })
      onChange(addThrow(draft, stepIndex, grenade))
      onSelectThrow(grenade.key)
    }
    onToolChange(null)
  }

  const dragged = (id: string, saved: RadarPoint): RadarPoint =>
    drag.draft?.id === id ? { x: drag.draft.x, y: drag.draft.y } : saved

  function handleKey(event: KeyboardEvent, id: string, spot: RadarPoint) {
    const delta = arrowSteps[event.key]
    if (!delta) return
    event.preventDefault()
    move(id, { x: clamp(spot.x + delta[0]), y: clamp(spot.y + delta[1]) })
  }

  const throws: RadarThrow[] = step.throws.map((grenade) => {
    const from =
      grenade.throwX === null || grenade.throwY === null
        ? null
        : dragged(`from:${grenade.key}`, { x: grenade.throwX, y: grenade.throwY })
    return {
      id: grenade.key,
      type: grenade.type,
      from,
      to: dragged(`to:${grenade.key}`, { x: grenade.landX, y: grenade.landY }),
      label: grenadeTypeLabels[grenade.type],
      dimmed: selectedThrow !== null && selectedThrow !== grenade.key,
    }
  })
  const selected = throws.find((item) => item.id === selectedThrow)
  const bench = draft.players.filter((player) => !step.positions.some((p) => p.slot === player.slot))

  const handle = (id: string, label: string, spot: RadarPoint, className: string, children?: ReactNode) => (
    <button
      key={id}
      type="button"
      data-compact
      aria-label={`${label} – przeciągnij lub przesuń strzałkami`}
      onPointerDown={(event) => drag.start(event, { id, ...spot })}
      onKeyDown={(event) => handleKey(event, id, spot)}
      style={place(spot)}
      // A tool's click has to reach the map, also on top of a marker.
      className={`absolute z-10 flex -translate-x-1/2 -translate-y-1/2 cursor-grab touch-none items-center justify-center rounded-full after:absolute after:-inset-2 active:cursor-grabbing ${tool ? 'pointer-events-none' : ''} ${className}`}
    >
      {children}
    </button>
  )

  return (
    <div
      className="flex flex-col gap-2"
      onPointerMove={drag.move}
      onPointerUp={handlePointerUp}
      onPointerCancel={drag.cancel}
    >
      <ThrowRadar
        mapName={mapName}
        throws={throws}
        isAnimated={false}
        hasReplay={false}
        surfaceRef={surfaceRef}
        onRadarClick={handleClick}
        imageClassName={tool ? 'cursor-crosshair' : ''}
      >
        <RouteLines players={draft.players} steps={draft.steps} stepIndex={stepIndex} />
        <PointMarks points={step.points} />
        {step.bombX !== null && step.bombY !== null && <BombMark x={step.bombX} y={step.bombY} />}

        {step.positions.map((position) => {
          const player = draft.players.find((candidate) => candidate.slot === position.slot)
          return handle(
            `player:${position.slot}`,
            player?.label ?? `Gracz ${position.slot}`,
            dragged(`player:${position.slot}`, position),
            `h-7 w-7 border-2 border-black/50 text-sm font-bold text-surface-page shadow-md ${sideStyles[side].badge}`,
            position.slot,
          )
        })}

        {bench.map((player) => {
          // Where a player dragged in from below would land.
          if (drag.draft?.id !== `player:${player.slot}` || !drag.draft.moved) return null
          return (
            <span
              key={player.slot}
              style={place(drag.draft)}
              className={`pointer-events-none absolute flex h-7 w-7 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full text-sm font-bold text-surface-page opacity-70 ${sideStyles[side].badge}`}
            >
              {player.slot}
            </span>
          )
        })}

        {selected?.from &&
          handle(
            `from:${selected.id}`,
            'Skąd leci granat',
            selected.from,
            `h-5 w-5 border-2 border-white ring-2 ring-primary-400 ${grenadeTypeColors[selected.type]}`,
          )}
        {selected?.to &&
          handle(
            `to:${selected.id}`,
            'Gdzie spada granat',
            selected.to,
            'h-7 w-7 border-2 border-white ring-2 ring-primary-400',
          )}
      </ThrowRadar>

      {bench.length > 0 && (
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-xs text-text-muted">Poza mapą (przeciągnij na radar):</span>
          {bench.map((player) => (
            <button
              key={player.slot}
              type="button"
              aria-label={`Ustaw na mapie: ${player.label}`}
              title={player.label}
              onPointerDown={(event) => drag.start(event, { id: `player:${player.slot}`, x: 0.5, y: 0.5 })}
              onClick={(event) => {
                // Keyboard only (the pointer is handled by the drag): to the middle, then the arrow keys.
                if (event.detail === 0)
                  onChange(setPosition(draft, stepIndex, player.slot, { x: 0.5, y: 0.5 }))
              }}
              className={`flex h-11 w-11 cursor-grab touch-none items-center justify-center rounded-full text-sm font-bold text-surface-page opacity-80 ${sideStyles[side].badge}`}
            >
              {player.slot}
            </button>
          ))}
        </div>
      )}

      {tool && (
        <div role="status" className="flex flex-wrap items-center gap-2 text-sm text-primary-300">
          {toolInstruction(tool)}
          <Button variant="ghost" size="sm" onClick={() => onToolChange(null)}>
            Anuluj
          </Button>
        </div>
      )}
    </div>
  )
}
