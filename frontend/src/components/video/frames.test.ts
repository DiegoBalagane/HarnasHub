import { describe, expect, it } from 'vitest'
import { formatVideoTime, frameTime } from './frames'

describe('frameTime', () => {
  it('lands in the middle of the neighbouring frame', () => {
    expect(frameTime(1, 1, 10)).toBeCloseTo(31.5 / 30)
    expect(frameTime(1, -1, 10)).toBeCloseTo(29.5 / 30)
    // From the middle of a frame a step moves exactly one frame.
    expect(frameTime(31.5 / 30, 1, 10)).toBeCloseTo(32.5 / 30)
  })

  it('stays inside the film', () => {
    expect(frameTime(0, -1, 10)).toBeCloseTo(0.5 / 30)
    expect(frameTime(10, 1, 10)).toBeCloseTo(299.5 / 30)
  })

  it('formats time', () => {
    expect(formatVideoTime(75.9)).toBe('1:15')
    expect(formatVideoTime(Number.NaN)).toBe('0:00')
  })
})
