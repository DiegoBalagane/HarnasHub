/** A spot on a map radar as fractions of its width and height, measured from the top left corner. */
export interface RadarPoint {
  x: number
  y: number
}

/** Where a grenade is thrown from and where it lands; either may be unknown. */
export interface ThrowPoints {
  from: RadarPoint | null
  to: RadarPoint | null
}

export const noThrowPoints: ThrowPoints = { from: null, to: null }

const toPoint = (x: number | null | undefined, y: number | null | undefined): RadarPoint | null =>
  x == null || y == null ? null : { x, y }

/** The spots stored on a library entry. */
export function throwPointsOf(nade: {
  throwX?: number | null
  throwY?: number | null
  landingX: number | null
  landingY: number | null
}): ThrowPoints {
  return { from: toPoint(nade.throwX, nade.throwY), to: toPoint(nade.landingX, nade.landingY) }
}

const samePoint = (a: RadarPoint | null, b: RadarPoint | null) => a?.x === b?.x && a?.y === b?.y

export const sameThrowPoints = (a: ThrowPoints, b: ThrowPoints) =>
  samePoint(a.from, b.from) && samePoint(a.to, b.to)
