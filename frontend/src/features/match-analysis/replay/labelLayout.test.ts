import { describe, expect, it } from 'vitest'
import { placeLabel, type LabelBox } from './labelLayout'

describe('placeLabel', () => {
  it('stacks labels of players standing together and leaves distant ones alone', () => {
    const placed: LabelBox[] = []

    expect(placeLabel(placed, 100, 50, 40, 12)).toBe(50)
    expect(placeLabel(placed, 110, 52, 40, 12)).toBe(28)
    expect(placeLabel(placed, 101, 50, 40, 12)).toBeLessThanOrEqual(16)
    expect(placeLabel(placed, 200, 50, 40, 12)).toBe(50)
  })
})
