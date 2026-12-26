import { describe, expect, it } from 'vitest'
import { fitDimensions, initialRange, moveRange, VideoError, remuxProblem } from './videoRules'

describe('initialRange', () => {
  it('keeps the beginning, at most 30 seconds', () => {
    expect(initialRange(12)).toEqual({ start: 0, end: 12 })
    expect(initialRange(90)).toEqual({ start: 0, end: 30 })
    expect(initialRange()).toEqual({ start: 0, end: 30 })
  })
})

describe('moveRange', () => {
  it('drags the end along when the start moves past it or too far from it', () => {
    expect(moveRange({ start: 0, end: 30 }, 'start', 45, 60)).toEqual({ start: 45, end: 60 })
    expect(moveRange({ start: 40, end: 50 }, 'start', 5, 60)).toEqual({ start: 5, end: 35 })
  })

  it('drags the start along when the end moves before it or too far from it', () => {
    expect(moveRange({ start: 40, end: 50 }, 'end', 20, 60)).toEqual({ start: 0, end: 20 })
    expect(moveRange({ start: 0, end: 30 }, 'end', 50, 60)).toEqual({ start: 20, end: 50 })
  })

  it('stays inside the recording and never gets empty', () => {
    expect(moveRange({ start: 0, end: 10 }, 'start', 99, 10)).toEqual({ start: 9, end: 10 })
    expect(moveRange({ start: 0, end: 10 }, 'end', -5, 10)).toEqual({ start: 0, end: 1 })
  })

  it('ignores an emptied number field', () => {
    const range = { start: 2, end: 8 }

    expect(moveRange(range, 'start', Number.NaN)).toBe(range)
  })
})

describe('fitDimensions', () => {
  it('fits inside 1080p in either orientation, with even sides and no enlarging', () => {
    expect(fitDimensions(2560, 1440)).toEqual({ width: 1920, height: 1080 })
    expect(fitDimensions(2560, 1080)).toEqual({ width: 1920, height: 810 })
    expect(fitDimensions(1440, 2560)).toEqual({ width: 1080, height: 1920 })
    expect(fitDimensions(1280, 720)).toEqual({ width: 1280, height: 720 })
    expect(fitDimensions(641, 359)).toEqual({ width: 642, height: 360 })
  })
})

describe('VideoError', () => {
  it('says what the player can do about it', () => {
    expect(new VideoError('no-encoder').message).toContain('YouTube')
  })
})

describe('remuxProblem', () => {
  const fits = { codec: 'avc', width: 1920, height: 1080, seconds: 29 }

  it('lets an H.264 recording within the server limits through', () => {
    expect(remuxProblem(fits)).toBeNull()
  })

  it.each([
    [{ ...fits, codec: 'hevc' }],
    [{ ...fits, codec: null }],
    [{ ...fits, width: 2560, height: 1440 }],
    [{ ...fits, seconds: 31 }],
  ])('refuses what only compression could fix: %o', (source) => {
    expect(remuxProblem(source)).toBe('no-encoder')
  })
})
