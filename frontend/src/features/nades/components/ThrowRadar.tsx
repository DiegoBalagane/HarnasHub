import {
  useId,
  useLayoutEffect,
  useRef,
  useState,
  type CSSProperties,
  type HTMLAttributes,
  type MouseEvent,
  type ReactNode,
  type Ref,
} from 'react'
import { Button } from '../../../components/ui/Button'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { grenadeStrokeColors, grenadeTypeColors, grenadeTypeMarks, grenadeTypes } from '../labels'
import type { RadarPoint } from '../throwPoints'

/** One grenade drawn on the radar. A path and a flight need both ends. */
export interface RadarThrow {
  id: string
  type: GrenadeType
  from: RadarPoint | null
  to: RadarPoint | null
  /** Shown when hovering a marker. */
  label?: string
  /** Faded, so that other throws stand out. */
  dimmed?: boolean
}

/** A playback clock owned by the caller, which then decides what of each throw is shown at any moment. */
export interface RadarClock {
  /** Calls the listener at once and on every change of the time; returns the way to stop. */
  subscribe: (listener: (t: number) => void) => () => void
  /** How far a throw's flight is at time `t`: null before it is thrown, 1 once it has landed. */
  flightAt: (id: string, t: number) => number | null
}

interface ThrowRadarProps {
  mapName: MapName
  throws: readonly RadarThrow[]
  /** Which ends get a marker; narrow it when the caller puts its own pins there. */
  markers?: 'both' | 'origin' | 'none'
  /** Off while a point is being dragged, so the flight does not restart on every move. */
  isAnimated?: boolean
  /** Drives the flights from outside instead of the built-in animation and its button. */
  clock?: RadarClock
  /** Off to leave the "replay" button out. */
  hasReplay?: boolean
  /** Extra layers on the radar (pins, drag handles), positioned in percentages. */
  children?: ReactNode
  /** The box those percentages refer to. */
  surfaceRef?: Ref<HTMLDivElement>
  surfaceProps?: HTMLAttributes<HTMLDivElement>
  /** Clicks on the map itself, not on the layers above it. */
  onRadarClick?: (event: MouseEvent<HTMLImageElement>) => void
  imageClassName?: string
  className?: string
}

const percent = (fraction: number) => `${fraction * 100}%`

const position = (point: RadarPoint): CSSProperties => ({ left: percent(point.x), top: percent(point.y) })

const hasPath = (item: RadarThrow): item is RadarThrow & { from: RadarPoint; to: RadarPoint } =>
  item.from !== null && item.to !== null

/** Map radar with grenade throws: a line with an arrow from where each is thrown to where it lands, coloured by type,
 * and an animated flight that can be replayed. */
export function ThrowRadar({
  mapName,
  throws,
  markers = 'both',
  isAnimated = true,
  clock,
  hasReplay = true,
  children,
  surfaceRef,
  surfaceProps,
  onRadarClick,
  imageClassName = '',
  className = '',
}: ThrowRadarProps) {
  const arrowId = useId()
  const [run, setRun] = useState(0)
  const rootRef = useRef<HTMLDivElement>(null)
  const paths = throws.filter(hasPath)

  // Written straight to the elements, so a playing clock does not render React every frame.
  useLayoutEffect(() => {
    if (!clock) return
    return clock.subscribe((t) => {
      const elements = rootRef.current?.querySelectorAll<HTMLElement | SVGElement>('[data-throw]') ?? []
      for (const element of elements) {
        const item = throws.find((candidate) => candidate.id === element.dataset.throw)
        if (!item) continue
        const progress = clock.flightAt(item.id, t)
        const { part } = element.dataset
        const isShown =
          progress !== null && (part === 'to' ? progress >= 1 : part === 'ball' ? progress < 1 : true)
        element.style.display = isShown ? '' : 'none'
        if (part === 'ball' && isShown && hasPath(item)) {
          element.style.left = percent(item.from.x + (item.to.x - item.from.x) * progress)
          element.style.top = percent(item.from.y + (item.to.y - item.from.y) * progress)
        }
      }
    })
  })
  // Flights that start on their own are skipped for people who asked for less motion; "replay" always plays.
  const auto = run === 0

  return (
    <div ref={rootRef} className={`flex w-full flex-col gap-2 ${className}`}>
      <div
        ref={surfaceRef}
        {...surfaceProps}
        className="relative w-full overflow-hidden rounded-xl bg-surface-page select-none"
      >
        <img
          src={`/maps/${mapName.toLowerCase()}.webp`}
          alt={`Radar mapy ${mapName}`}
          draggable={false}
          onClick={onRadarClick}
          className={`block h-auto w-full ${imageClassName}`}
        />

        <svg aria-hidden="true" className="pointer-events-none absolute inset-0 h-full w-full">
          <defs>
            {grenadeTypes.map((type) => (
              <marker
                key={type}
                id={`${arrowId}-${type}`}
                viewBox="0 0 10 10"
                // Past the tip, so the arrow stops short of the marker at the end of the line.
                refX={23}
                refY={5}
                markerWidth={12}
                markerHeight={12}
                markerUnits="userSpaceOnUse"
                orient="auto"
                overflow="visible"
              >
                <path d="M0 0L10 5L0 10z" fill={grenadeStrokeColors[type]} stroke="#000" strokeWidth={0.8} />
              </marker>
            ))}
          </defs>
          {paths.map((item) => {
            const line = {
              x1: percent(item.from.x),
              y1: percent(item.from.y),
              x2: percent(item.to.x),
              y2: percent(item.to.y),
            }
            return (
              <g key={item.id} data-throw={item.id} data-part="line" opacity={item.dimmed ? 0.25 : 1}>
                <line {...line} stroke="#000" strokeOpacity={0.7} strokeWidth={5} strokeLinecap="round" />
                <line
                  {...line}
                  stroke={grenadeStrokeColors[item.type]}
                  strokeWidth={2.5}
                  markerEnd={`url(#${arrowId}-${item.type})`}
                />
              </g>
            )
          })}
        </svg>

        {markers !== 'none' &&
          throws.map((item) => (
            <div key={item.id} className="contents">
              {item.from && (
                <span
                  data-throw={item.id}
                  data-part="from"
                  title={item.label}
                  style={position(item.from)}
                  className={`${item.dimmed ? 'opacity-25' : ''} pointer-events-none absolute h-4 w-4 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-white shadow ${grenadeTypeColors[item.type]}`}
                />
              )}
              {markers === 'both' && item.to && (
                <span
                  data-throw={item.id}
                  data-part="to"
                  title={item.label}
                  style={position(item.to)}
                  className={`${item.dimmed ? 'opacity-25' : ''} pointer-events-none absolute flex h-6 w-6 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full border border-black/40 text-[10px] font-bold text-surface-page shadow ${grenadeTypeColors[item.type]}`}
                >
                  {grenadeTypeMarks[item.type]}
                </span>
              )}
            </div>
          ))}

        {children}

        {clock &&
          paths.map((item) => (
            <span
              key={item.id}
              data-throw={item.id}
              data-part="ball"
              aria-hidden="true"
              style={{ display: 'none' }}
              className={`pointer-events-none absolute h-3 w-3 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-white ${grenadeTypeColors[item.type]}`}
            />
          ))}

        {!clock &&
          isAnimated &&
          paths.map((item) => (
            // A new key restarts the animation: after "replay" and when an end moves.
            <div
              key={`${item.id}:${item.from.x}:${item.from.y}:${item.to.x}:${item.to.y}:${run}`}
              aria-hidden="true"
              className="contents"
            >
              <span
                className={`throw-flight ${auto ? 'throw-auto' : ''}`}
                style={
                  {
                    '--from-x': percent(item.from.x),
                    '--from-y': percent(item.from.y),
                    '--to-x': percent(item.to.x),
                    '--to-y': percent(item.to.y),
                  } as CSSProperties
                }
              >
                <span className={`throw-ball ${grenadeTypeColors[item.type]}`} />
              </span>
              <span
                className={`throw-burst ${auto ? 'throw-auto' : ''}`}
                style={{ ...position(item.to), borderColor: grenadeStrokeColors[item.type] }}
              />
            </div>
          ))}
      </div>

      {!clock && hasReplay && paths.length > 0 && (
        <Button variant="secondary" size="sm" className="self-start" onClick={() => setRun(run + 1)}>
          ▶ Odtwórz lot
        </Button>
      )}
    </div>
  )
}
