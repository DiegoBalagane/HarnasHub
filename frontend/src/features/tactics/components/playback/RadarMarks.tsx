import type { TacticPoint } from '../../../../services/tacticsApi'

const position = (x: number, y: number) => ({ left: `${x * 100}%`, top: `${y * 100}%` })

/** The dropped or planted bomb. */
export function BombMark({ x, y }: { x: number; y: number }) {
  return (
    <span
      title="Bomba"
      style={position(x, y)}
      className="pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 rounded border-2 border-white bg-danger-700 px-1 text-[10px] font-bold text-white"
    >
      C4
    </span>
  )
}

/** Numbered marks of a step's notes; the numbers match the list beside the radar. */
export function PointMarks({ points }: { points: readonly TacticPoint[] }) {
  return points.map((point, index) => (
    <span
      key={index}
      title={point.description ?? `Notatka ${index + 1}`}
      style={position(point.x, point.y)}
      className="absolute flex h-5 w-5 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded border border-black/40 bg-primary-300 text-[10px] font-bold text-primary-950"
    >
      {index + 1}
    </span>
  ))
}
