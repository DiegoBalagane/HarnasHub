import { useId } from 'react'
import type { MapName } from '../../../services/nadesApi'
import { mapAspectRatios } from '../labels'
import { aimPoint, approachOf, type LineupStance } from '../lineup'
import type { RadarPoint } from '../throwPoints'

const AIM_ARROW_LENGTH = 0.12
const percent = (fraction: number) => `${fraction * 100}%`

/** Layer of a radar: a white arrow from the throw spot in the direction to aim, and a dashed line of the run-up. */
export function AimArrow({
  mapName,
  from,
  lineup,
}: {
  mapName: MapName
  from: RadarPoint
  lineup: LineupStance
}) {
  const arrowId = useId()
  const aim = aimPoint(from, lineup.yaw, AIM_ARROW_LENGTH, mapAspectRatios[mapName])
  const approach = approachOf(lineup)

  return (
    <svg aria-hidden="true" className="pointer-events-none absolute inset-0 h-full w-full">
      <defs>
        <marker
          id={arrowId}
          viewBox="0 0 10 10"
          refX={9}
          refY={5}
          markerWidth={10}
          markerHeight={10}
          markerUnits="userSpaceOnUse"
          orient="auto"
        >
          <path d="M0 0L10 5L0 10z" fill="#fff" />
        </marker>
      </defs>
      {approach && (
        <line
          x1={percent(approach.x)}
          y1={percent(approach.y)}
          x2={percent(from.x)}
          y2={percent(from.y)}
          stroke="#fff"
          strokeWidth={2}
          strokeDasharray="4 3"
        />
      )}
      <line
        x1={percent(from.x)}
        y1={percent(from.y)}
        x2={percent(aim.x)}
        y2={percent(aim.y)}
        stroke="#fff"
        strokeWidth={2.5}
        markerEnd={`url(#${arrowId})`}
      />
    </svg>
  )
}
