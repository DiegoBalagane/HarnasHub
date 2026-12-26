/** A player's dot and the width of the name to be written next to it. */
export interface LabelledDot {
  id: number
  x: number
  y: number
  width: number
}

/** Where a name goes: centre x and baseline y. */
export interface PlacedLabel {
  id: number
  x: number
  y: number
  width: number
  /** The name stands away from its dot, so a line should lead to it. */
  isDetached: boolean
}

interface Rect {
  left: number
  right: number
  top: number
  bottom: number
}

interface Metrics {
  lineHeight: number
  dotRadius: number
}

const GAP = 3
// Room the place above the dot needs before a name moves back into it; without it names flip at the boundary.
const RETURN_MARGIN = 2
// A held place survives a graze this deep: two players shuffling on their spawn must not reshuffle the names.
const KEEP_TOLERANCE = 2
const LEVELS = 6
const SIDE_ROWS = [0, -1, 1, -2, 2]

/** Places a name can take around its dot, best first; the first four touch the dot. */
function candidates(dot: LabelledDot, { lineHeight, dotRadius }: Metrics) {
  const above = dot.y - dotRadius - GAP
  const below = dot.y + dotRadius + GAP + lineHeight
  const middle = dot.y + lineHeight / 2
  const side = dotRadius + GAP + dot.width / 2
  const nearest = [
    { x: dot.x, y: above },
    { x: dot.x, y: below },
    { x: dot.x + side, y: middle },
    { x: dot.x - side, y: middle },
  ]
  const farther = []
  for (let level = 1; level < LEVELS; level++) {
    farther.push({ x: dot.x, y: above - level * lineHeight }, { x: dot.x, y: below + level * lineHeight })
  }
  for (const row of SIDE_ROWS.slice(1)) {
    farther.push(
      { x: dot.x + side, y: middle + row * lineHeight },
      { x: dot.x - side, y: middle + row * lineHeight },
    )
  }
  return [...nearest, ...farther]
}

const overlaps = (a: Rect, b: Rect) =>
  a.left < b.right && b.left < a.right && a.top < b.bottom && b.top < a.bottom

/**
 * Puts each name where it covers no dot and no other name. `memory` holds each player's last place, so a name stays put
 * while that place is free and the picture does not twitch between frames.
 */
export function layoutLabels(
  dots: LabelledDot[],
  bounds: { width: number; height: number },
  metrics: Metrics,
  memory: Map<number, number>,
): PlacedLabel[] {
  const { lineHeight, dotRadius } = metrics
  const taken: Rect[] = dots.map((dot) => ({
    left: dot.x - dotRadius,
    right: dot.x + dotRadius,
    top: dot.y - dotRadius,
    bottom: dot.y + dotRadius,
  }))

  return dots.map((dot) => {
    const places = candidates(dot, metrics)
    const half = dot.width / 2
    // Slid sideways rather than dropped when the player stands at the edge of the map.
    const rectAt = ({ x, y }: { x: number; y: number }) => {
      const centre = Math.min(Math.max(x, half), bounds.width - half)
      return { left: centre - half, right: centre + half, top: y - lineHeight, bottom: y }
    }
    const isFree = (index: number, margin = 0) => {
      const { left, right, top, bottom } = rectAt(places[index])
      const room = { left: left - margin, right: right + margin, top: top - margin, bottom: bottom + margin }
      return top >= 0 && bottom <= bounds.height && !taken.some((other) => overlaps(room, other))
    }

    const last = memory.get(dot.id)
    let chosen =
      last !== undefined && isFree(last, -KEEP_TOLERANCE)
        ? last
        : places.findIndex((_, index) => isFree(index))
    // Back above the dot as soon as there is clear room, not only when the current place gets covered.
    if (chosen > 0 && isFree(0, chosen === last ? RETURN_MARGIN : 0)) chosen = 0
    if (chosen < 0) chosen = 0

    memory.set(dot.id, chosen)
    const rect = rectAt(places[chosen])
    taken.push(rect)
    return { id: dot.id, x: rect.left + half, y: rect.bottom, width: dot.width, isDetached: chosen > 3 }
  })
}
