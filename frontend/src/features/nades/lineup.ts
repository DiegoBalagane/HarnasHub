import type { TacticThrowLineup } from '../../services/tacticsApi'
import type { RadarPoint } from './throwPoints'

/** Where to stand and aim, as it comes from a demo: world coordinates and view angles in degrees. */
export type LineupStance = Omit<TacticThrowLineup, 'approachX' | 'approachY'> & {
  /** Radar fractions of where the run or jump started; missing or null for a throw from standing. */
  approachX?: number | null
  approachY?: number | null
}

const movementLabels: Record<LineupStance['movement'], string> = {
  Standing: 'stojąc',
  Walking: 'w marszu',
  Running: 'w biegu',
  Jumping: 'z wyskoku',
}

/** "z wyskoku, w kucki"; a crouched throw from standing is just "w kucki". */
export const formatMovement = ({ movement, crouched }: Pick<LineupStance, 'movement' | 'crouched'>) => {
  if (!crouched) return movementLabels[movement]
  return movement === 'Standing' ? 'w kucki' : `${movementLabels[movement]}, w kucki`
}

/** Where the run or jump towards the throw spot started; null for a throw from standing. */
export const approachOf = ({ approachX, approachY }: LineupStance): RadarPoint | null =>
  approachX != null && approachY != null ? { x: approachX, y: approachY } : null

/** Console commands putting a player at the lineup spot (approximate height). */
export const setposCommand = ({
  x,
  y,
  z,
  pitch,
  yaw,
}: Pick<LineupStance, 'x' | 'y' | 'z' | 'pitch' | 'yaw'>) =>
  `setpos ${x.toFixed(0)} ${y.toFixed(0)} ${z.toFixed(0)}; setang ${pitch.toFixed(1)} ${yaw.toFixed(1)} 0`

/** Aim within this many degrees of level counts as straight ahead. */
const LEVEL_AIM_DEGREES = 5

/** How high to aim; a negative pitch looks up. */
export function formatPitch(pitch: number): string {
  if (Math.abs(pitch) <= LEVEL_AIM_DEGREES) return 'na wprost'
  return `ok. ${Math.round(Math.abs(pitch))}° ${pitch < 0 ? 'w górę' : 'w dół'}`
}

/** The radar spot `length` image widths away from `from` in the view direction. World Y grows upwards and the radar
 * images are not square, so the direction is taken in image pixels; `aspect` is the image width over its height. */
export function aimPoint(from: RadarPoint, yaw: number, length: number, aspect: number): RadarPoint {
  const radians = (yaw * Math.PI) / 180
  return { x: from.x + Math.cos(radians) * length, y: from.y - Math.sin(radians) * length * aspect }
}
