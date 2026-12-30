import { useId } from 'react'
import type { TacticPlayer, TacticStep } from '../../../../services/tacticsApi'
import { playerRoute } from '../../playback/tacticTimeline'

interface RouteLinesProps {
  players: readonly TacticPlayer[]
  steps: readonly TacticStep[]
  stepIndex: number
  /** Only this player's way stands out. */
  selectedSlot?: number | null
}

const percent = (fraction: number) => `${fraction * 100}%`

/** Arrows showing where each player goes next; a rotation is thick and dashed. */
export function RouteLines({ players, steps, stepIndex, selectedSlot = null }: RouteLinesProps) {
  const arrowId = useId()

  return (
    <svg aria-hidden="true" className="pointer-events-none absolute inset-0 h-full w-full">
      <defs>
        <marker
          id={arrowId}
          viewBox="0 0 10 10"
          refX={9}
          refY={5}
          markerWidth={11}
          markerHeight={11}
          markerUnits="userSpaceOnUse"
          orient="auto"
        >
          <path d="M0 0L10 5L0 10z" fill="#fff" stroke="#000" strokeWidth={0.8} />
        </marker>
      </defs>
      {players.map(({ slot }) => {
        const route = playerRoute(steps, stepIndex, slot)
        if (route.length < 2) return null

        const isRotation = steps[stepIndex].positions.find((p) => p.slot === slot)?.isRotation
        return (
          <g key={slot} opacity={selectedSlot === null || selectedSlot === slot ? 0.9 : 0.2}>
            {route.slice(1).map((point, i) => {
              const line = {
                x1: percent(route[i].x),
                y1: percent(route[i].y),
                x2: percent(point.x),
                y2: percent(point.y),
              }
              return (
                <g key={i}>
                  <line {...line} stroke="#000" strokeOpacity={0.6} strokeWidth={isRotation ? 7 : 4} />
                  <line
                    {...line}
                    stroke="#fff"
                    strokeWidth={isRotation ? 4 : 2}
                    strokeDasharray={isRotation ? '9 5' : undefined}
                    markerEnd={i === route.length - 2 ? `url(#${arrowId})` : undefined}
                  />
                </g>
              )
            })}
          </g>
        )
      })}
    </svg>
  )
}
