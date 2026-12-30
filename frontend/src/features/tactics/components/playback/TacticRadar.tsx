import { useLayoutEffect, useMemo, useRef } from 'react'
import type { MapSide } from '../../../../services/mapStrategyApi'
import type { MapName } from '../../../../services/nadesApi'
import type { TacticPlayer, TacticStep } from '../../../../services/tacticsApi'
import { sideStyles } from '../../../map-strategy/labels'
import { ThrowRadar, type RadarClock, type RadarThrow } from '../../../nades/components/ThrowRadar'
import { grenadeStrokeColors, grenadeTypeLabels } from '../../../nades/labels'
import {
  cloudsOf,
  flightProgress,
  playerAt,
  progressAt,
  roundSecond,
  throwStarts,
  type TimelineStep,
} from '../../playback/tacticTimeline'
import { BombMark, PointMarks } from './RadarMarks'
import { RouteLines } from './RouteLines'

interface TacticRadarProps {
  mapName: MapName
  side: MapSide
  players: readonly TacticPlayer[]
  steps: readonly TacticStep[]
  stepIndex: number
  timeline: readonly TimelineStep[]
  subscribe: (listener: (t: number) => void) => () => void
  mySlots: readonly number[]
  selectedSlot: number | null
  onSelectSlot: (slot: number) => void
  /** Keeps the step as a still picture, for people who asked for less motion. */
  isStill: boolean
}

const percent = (fraction: number) => `${fraction * 100}%`

/** The radar of one step. At its start it shows the plan: everyone's spot, the ways ahead and every throw. While the
 * clock runs, players walk and grenades fly. */
export function TacticRadar({
  mapName,
  side,
  players,
  steps,
  stepIndex,
  timeline,
  subscribe,
  mySlots,
  selectedSlot,
  onSelectSlot,
  isStill,
}: TacticRadarProps) {
  const layerRef = useRef<HTMLDivElement>(null)
  const step = steps[stepIndex]

  const throws: RadarThrow[] = step.throws.map((grenade, index) => ({
    id: `${stepIndex}:${index}`,
    type: grenade.type,
    from:
      grenade.throwX === null || grenade.throwY === null ? null : { x: grenade.throwX, y: grenade.throwY },
    to: { x: grenade.landX, y: grenade.landY },
    label: grenadeTypeLabels[grenade.type],
    dimmed: selectedSlot !== null && grenade.slot !== selectedSlot,
  }))
  const clouds = useMemo(() => cloudsOf(steps, stepIndex), [steps, stepIndex])
  const starts = useMemo(() => throwStarts(steps, timeline, stepIndex), [steps, timeline, stepIndex])

  const progressOf = (t: number) => (isStill ? 0 : progressAt(timeline, stepIndex, t))
  const clock: RadarClock = {
    subscribe,
    flightAt: (id, t) => {
      // At the very start of a step every throw is drawn as landed: the plan.
      if (progressOf(t) === 0) return 1
      const index = Number(id.split(':')[1])
      return flightProgress(starts[index], t - timeline[stepIndex].start)
    },
  }

  // Written straight to the elements, so a playing clock does not render React every frame.
  useLayoutEffect(
    () =>
      subscribe((t) => {
        const progress = isStill ? 0 : progressAt(timeline, stepIndex, t)
        const elapsed = t - timeline[stepIndex].start
        const second = roundSecond(steps, stepIndex, progress)
        const elements = layerRef.current?.querySelectorAll<HTMLElement>('[data-slot],[data-cloud]') ?? []

        for (const element of elements) {
          if (element.dataset.slot) {
            const spot = playerAt(steps, stepIndex, Number(element.dataset.slot), progress)
            element.style.display = spot ? '' : 'none'
            if (spot) {
              element.style.left = percent(spot.x)
              element.style.top = percent(spot.y)
            }
          } else {
            const cloud = clouds.find((candidate) => candidate.id === element.dataset.cloud)
            const hasLanded =
              cloud?.throwIndex === null ||
              progress === 0 ||
              flightProgress(starts[cloud?.throwIndex ?? 0], elapsed) === 1
            const hasFaded = cloud?.until != null && second !== null && second >= cloud.until
            element.style.display = cloud && hasLanded && !hasFaded ? '' : 'none'
          }
        }
      }),
    [subscribe, timeline, steps, stepIndex, clouds, starts, isStill],
  )

  return (
    <ThrowRadar mapName={mapName} throws={throws} clock={clock}>
      <div ref={layerRef} className="contents">
        {clouds.map((cloud) => (
          <span
            key={cloud.id}
            data-cloud={cloud.id}
            aria-hidden="true"
            style={{
              left: percent(cloud.x),
              top: percent(cloud.y),
              backgroundColor: grenadeStrokeColors[cloud.type],
            }}
            className="pointer-events-none absolute aspect-square w-[8%] -translate-x-1/2 -translate-y-1/2 rounded-full opacity-45"
          />
        ))}

        <RouteLines players={players} steps={steps} stepIndex={stepIndex} selectedSlot={selectedSlot} />
        <PointMarks points={step.points} />
        {step.bombX !== null && step.bombY !== null && <BombMark x={step.bombX} y={step.bombY} />}

        {players.map((player) => {
          const position = step.positions.find((candidate) => candidate.slot === player.slot)
          if (!position) return null

          const isMine = mySlots.includes(player.slot)
          return (
            <button
              key={player.slot}
              type="button"
              data-slot={player.slot}
              data-compact
              aria-label={`${player.label}${isMine ? ' (Ty)' : ''}`}
              aria-pressed={selectedSlot === player.slot}
              title={player.label}
              onClick={() => onSelectSlot(player.slot)}
              style={{ left: percent(position.x), top: percent(position.y) }}
              className={`absolute flex h-7 w-7 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full border-2 text-sm font-bold text-surface-page shadow-md after:absolute after:-inset-2 ${sideStyles[side].badge} ${
                isMine ? 'z-10 border-white ring-4 ring-primary-400' : 'border-black/50'
              } ${selectedSlot === null || selectedSlot === player.slot ? '' : 'opacity-40'}`}
            >
              {player.slot}
              {isMine && (
                <span className="pointer-events-none absolute top-full mt-1 rounded bg-primary-400 px-1 text-[10px] leading-tight text-primary-950">
                  TY
                </span>
              )}
            </button>
          )
        })}
      </div>
    </ThrowRadar>
  )
}
