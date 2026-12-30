import { describe, expect, it } from 'vitest'
import type { TacticStep, TacticThrow } from '../../../services/tacticsApi'
import {
  buildTimeline,
  cloudsOf,
  flightProgress,
  playerAt,
  playerRoute,
  pointAlong,
  progressAt,
  roundSecond,
  stepAt,
  throwStarts,
  timelineDuration,
} from './tacticTimeline'

const step = (second: number | null, changes: Partial<TacticStep> = {}): TacticStep => ({
  phase: 'Other',
  second,
  title: 'Moment',
  description: null,
  bombX: null,
  bombY: null,
  positions: [],
  throws: [],
  points: [],
  ...changes,
})

const at = (slot: number, x: number, y: number, path: number[] = []) => ({
  slot,
  x,
  y,
  path,
  isRotation: false,
  note: null,
})

const grenade = (type: TacticThrow['type'], second: number | null): TacticThrow => ({
  slot: 1,
  type,
  throwX: 0.1,
  throwY: 0.1,
  landX: 0.5,
  landY: 0.5,
  second,
  purpose: null,
  nadeEntryId: null,
  lineup: null,
})

describe('buildTimeline', () => {
  it('halves the real time within 3 to 10 seconds and takes 5 without times', () => {
    const timeline = buildTimeline([step(0), step(2), step(18), step(80), step(null)])

    expect(timeline.map((entry) => entry.duration)).toEqual([3, 8, 10, 5, 5])
    expect(timeline.map((entry) => entry.start)).toEqual([0, 3, 11, 21, 26])
    expect(timelineDuration(timeline)).toBe(31)
  })

  it('finds the step and progress of a time', () => {
    const timeline = buildTimeline([step(null), step(null)])

    expect(stepAt(timeline, 4.9)).toBe(0)
    expect(stepAt(timeline, 5)).toBe(1)
    expect(stepAt(timeline, 10)).toBe(1)
    expect(progressAt(timeline, 1, 7.5)).toBe(0.5)
  })

  it('moves the round clock towards the next step', () => {
    expect(roundSecond([step(10), step(30)], 0, 0.5)).toBe(20)
    expect(roundSecond([step(null), step(30)], 0, 0.5)).toBeNull()
    expect(roundSecond([step(10)], 0, 0.5)).toBe(10)
  })
})

describe('players', () => {
  const steps = [
    step(0, { positions: [at(1, 0, 0, [0.4, 0]), at(2, 0.1, 0.1, [0.3, 0.1])] }),
    step(10, { positions: [at(1, 0.4, 0.4, [0.9, 0.9])] }),
  ]

  it('goes through the waypoints to the next spot, and nowhere in the last step', () => {
    expect(playerRoute(steps, 0, 1)).toEqual([
      { x: 0, y: 0 },
      { x: 0.4, y: 0 },
      { x: 0.4, y: 0.4 },
    ])
    expect(playerRoute(steps, 1, 1)).toEqual([{ x: 0.4, y: 0.4 }])
    expect(pointAlong(playerRoute(steps, 0, 1), 0.5)).toEqual({ x: 0.4, y: 0 })
  })

  it('disappears at the end of the way when not in the next step', () => {
    expect(playerAt(steps, 0, 2, 0.5)).not.toBeNull()
    expect(playerAt(steps, 0, 2, 1)).toBeNull()
    expect(playerAt(steps, 1, 2, 0)).toBeNull()
  })
})

describe('throws', () => {
  it('starts timed throws where they happened, at the latest at 70 percent, and untimed ones in turn', () => {
    const steps = [
      step(0, { throws: [grenade('Flash', 4), grenade('Flash', 20), grenade('Frag', null)] }),
      step(20),
    ]

    expect(throwStarts(steps, buildTimeline(steps), 0)).toEqual([2, 7, 0])
    expect(flightProgress(2, 1)).toBeNull()
    expect(flightProgress(2, 2.6)).toBeCloseTo(0.5)
    expect(flightProgress(2, 9)).toBe(1)
  })

  it('keeps a smoke in later steps until it fades, and only in its step without a time', () => {
    const steps = [
      step(0, { throws: [grenade('Smoke', 5), grenade('Smoke', null), grenade('Flash', 5)] }),
      step(10),
      step(30),
    ]

    expect(cloudsOf(steps, 0).map((cloud) => cloud.id)).toEqual(['0:0', '0:1'])
    expect(cloudsOf(steps, 1).map((cloud) => cloud.id)).toEqual(['0:0'])
    expect(cloudsOf(steps, 2)).toEqual([])
  })
})
