import { useRef, type KeyboardEvent, type MouseEvent } from 'react'
import { Button } from '../../../components/ui/Button'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { toFraction, useRadarPinDrag } from '../../map-strategy/hooks/useRadarPinDrag'
import { grenadeTypeColors, grenadeTypeMarks } from '../labels'
import { noThrowPoints, type RadarPoint, type ThrowPoints } from '../throwPoints'
import { ThrowRadar } from './ThrowRadar'

interface ThrowPickerProps {
  mapName: MapName
  type: GrenadeType
  value: ThrowPoints
  onChange: (points: ThrowPoints) => void
  disabled?: boolean
}

type End = keyof ThrowPoints

const ends: readonly End[] = ['from', 'to']
const endLabels: Record<End, string> = { from: 'Skąd rzucasz', to: 'Gdzie spada' }
const endCaptions: Record<End, string> = { from: 'skąd', to: 'dokąd' }

const arrowSteps: Record<string, [number, number]> = {
  ArrowLeft: [-0.01, 0],
  ArrowRight: [0.01, 0],
  ArrowUp: [0, -0.01],
  ArrowDown: [0, 0.01],
}

const clamp = (value: number) => Math.min(1, Math.max(0, value))

function instruction({ from, to }: ThrowPoints): string {
  if (!from && !to) return '1. Kliknij na mapie, skąd rzucasz.'
  if (!from) return 'Kliknij na mapie, skąd rzucasz.'
  if (!to) return '2. Teraz kliknij, gdzie granat spada.'
  return 'Gotowe. Przeciągnij punkt, żeby go poprawić.'
}

/** Picks the two spots of a throw on the radar: the first click is where it is thrown from, the second where it lands.
 * Both can then be dragged (or nudged with the arrow keys) and cleared. */
export function ThrowPicker({ mapName, type, value, onChange, disabled = false }: ThrowPickerProps) {
  const surfaceRef = useRef<HTMLDivElement>(null)
  const drag = useRadarPinDrag(surfaceRef, {
    onTap: () => {},
    onDrop: (end, x, y, done) => {
      onChange({ ...value, [end]: { x, y } })
      done()
    },
  })

  const points: ThrowPoints = drag.draft
    ? { ...value, [drag.draft.id]: { x: drag.draft.x, y: drag.draft.y } }
    : value
  const nextEnd = !value.from ? 'from' : !value.to ? 'to' : null

  function handleClick(event: MouseEvent<HTMLImageElement>) {
    if (disabled || !nextEnd) return
    const point = toFraction(event.currentTarget.getBoundingClientRect(), event.clientX, event.clientY)
    onChange({ ...value, [nextEnd]: point })
  }

  function handleKey(event: KeyboardEvent, end: End, point: RadarPoint) {
    const step = arrowSteps[event.key]
    if (!step) return
    event.preventDefault()
    onChange({ ...value, [end]: { x: clamp(point.x + step[0]), y: clamp(point.y + step[1]) } })
  }

  return (
    <div className="mx-auto flex w-full max-w-md flex-col gap-2">
      <p role="status" className="text-sm text-text">
        {instruction(value)}
      </p>

      <ThrowRadar
        mapName={mapName}
        throws={[{ id: 'picked', type, ...points }]}
        markers="none"
        isAnimated={drag.draft === null}
        surfaceRef={surfaceRef}
        surfaceProps={{ onPointerMove: drag.move, onPointerUp: drag.end, onPointerCancel: drag.cancel }}
        onRadarClick={handleClick}
        imageClassName={!disabled && nextEnd ? 'cursor-crosshair' : ''}
      >
        {ends.map((end) => {
          const point = points[end]
          if (!point) return null
          return (
            <button
              key={end}
              type="button"
              disabled={disabled}
              aria-label={`${endLabels[end]} – przeciągnij lub przesuń strzałkami`}
              onPointerDown={(event) => drag.start(event, { id: end, ...point })}
              onKeyDown={(event) => handleKey(event, end, point)}
              style={{ left: `${point.x * 100}%`, top: `${point.y * 100}%` }}
              // A 44px hit area around a smaller dot, easy to grab with a finger.
              className="absolute z-10 flex h-11 w-11 -translate-x-1/2 -translate-y-1/2 cursor-grab touch-none items-center justify-center rounded-full active:cursor-grabbing"
            >
              <span
                className={`flex items-center justify-center rounded-full font-bold text-surface-page shadow-md ${grenadeTypeColors[type]} ${
                  end === 'from' ? 'h-4 w-4 border-2 border-white' : 'h-7 w-7 border border-black/40 text-xs'
                }`}
              >
                {end === 'to' && grenadeTypeMarks[type]}
              </span>
              <span className="pointer-events-none absolute top-full -mt-1 rounded bg-black/75 px-1 text-[10px] text-white">
                {endCaptions[end]}
              </span>
            </button>
          )
        })}
      </ThrowRadar>

      {(value.from || value.to) && (
        <Button
          variant="ghost"
          size="sm"
          className="self-start"
          disabled={disabled}
          onClick={() => onChange(noThrowPoints)}
        >
          Wyczyść punkty
        </Button>
      )}
    </div>
  )
}
