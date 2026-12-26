import { describe, expect, it } from 'vitest'
import { layoutLabels, type LabelledDot, type PlacedLabel } from './labelLayout'

const bounds = { width: 360, height: 360 }
const metrics = { lineHeight: 11, dotRadius: 6 }
const dot = (id: number, x: number, y: number): LabelledDot => ({ id, x, y, width: 44 })

interface Rect {
  left: number
  right: number
  top: number
  bottom: number
}

const textRect = (label: PlacedLabel): Rect => ({
  left: label.x - label.width / 2,
  right: label.x + label.width / 2,
  top: label.y - metrics.lineHeight,
  bottom: label.y,
})
const dotRect = ({ x, y }: LabelledDot): Rect => ({
  left: x - metrics.dotRadius,
  right: x + metrics.dotRadius,
  top: y - metrics.dotRadius,
  bottom: y + metrics.dotRadius,
})
const overlap = (a: Rect, b: Rect) =>
  a.left < b.right && b.left < a.right && a.top < b.bottom && b.top < a.bottom

/** Five players of a side on their spawn, a few pixels apart, near the edge of the map. */
const spawn = [dot(0, 30, 24), dot(1, 36, 26), dot(2, 28, 32), dot(3, 42, 22), dot(4, 34, 36)]

function expectReadable(dots: LabelledDot[], labels: PlacedLabel[]) {
  expect(labels).toHaveLength(dots.length)
  labels.forEach((label, index) => {
    const rect = textRect(label)
    expect(rect.left).toBeGreaterThanOrEqual(0)
    expect(rect.right).toBeLessThanOrEqual(bounds.width)
    expect(rect.top).toBeGreaterThanOrEqual(0)
    expect(dots.filter((other) => overlap(rect, dotRect(other)))).toEqual([])
    expect(labels.slice(index + 1).filter((other) => overlap(rect, textRect(other)))).toEqual([])
  })
}

describe('layoutLabels', () => {
  it('writes the name of a lone player right above the dot', () => {
    const [label] = layoutLabels([dot(0, 100, 100)], bounds, metrics, new Map())

    expect(label).toMatchObject({ x: 100, y: 91, isDetached: false })
  })

  it('keeps every name of a crowded spawn clear of the dots, the other names and the edge', () => {
    expectReadable(spawn, layoutLabels(spawn, bounds, metrics, new Map()))
  })

  it('does not move a name between frames while its place stays free', () => {
    const memory = new Map<number, number>()
    const before = layoutLabels(spawn, bounds, metrics, memory)
    const jittered = spawn.map((player, index) =>
      dot(player.id, player.x + (index % 2 ? 0.6 : -0.6), player.y + 0.4),
    )

    const after = layoutLabels(jittered, bounds, metrics, memory)

    after.forEach((label, index) => {
      expect(Math.abs(label.x - before[index].x)).toBeLessThan(1)
      expect(Math.abs(label.y - before[index].y)).toBeLessThan(1)
    })
  })

  it('brings a name back above its player once the others have left', () => {
    const memory = new Map<number, number>()
    layoutLabels(spawn, bounds, metrics, memory)

    const [label] = layoutLabels([dot(4, 200, 200)], bounds, metrics, memory)

    expect(label).toMatchObject({ x: 200, y: 191 })
  })
})
