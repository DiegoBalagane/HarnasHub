import { afterEach, describe, expect, it } from 'vitest'
import { dayPayload, presetRanges, quickRanges, rememberRange, rememberedRange, savedHours } from './hours'

describe('hours', () => {
  afterEach(() => localStorage.clear())

  it('offers the presets and puts another remembered range first', () => {
    expect(quickRanges()).toEqual(presetRanges)

    rememberRange({ from: '20:00', to: '23:30' })

    expect(rememberedRange()).toEqual({ from: '20:00', to: '23:30' })
    expect(quickRanges()).toEqual([{ from: '20:00', to: '23:30' }, ...presetRanges])
  })

  it('maps an answer to the day status, without hours for a full day or off', () => {
    expect(dayPayload('2026-10-07', 'fullDay', null)).toMatchObject({
      status: 'Available',
      availableFromLocal: null,
    })
    expect(dayPayload('2026-10-07', { from: '18:00', to: '22:00' }, 'x')).toMatchObject({
      status: 'PartiallyAvailable',
      availableFromLocal: '18:00',
      availableToLocal: '22:00',
      note: 'x',
    })
    expect(dayPayload('2026-10-07', 'off', null)).toMatchObject({ status: 'Off', availableToLocal: null })
  })

  it('has no saved hours for days that are off or unanswered', () => {
    const day = { date: '2026-10-07', from: null, to: null, isVacation: false, note: null }

    expect(savedHours({ ...day, status: 'Off' })).toBeNull()
    expect(savedHours({ ...day, status: 'NotSet' })).toBeNull()
    expect(savedHours({ ...day, status: 'Available' })).toBe('fullDay')
    expect(savedHours({ ...day, status: 'PartiallyAvailable', from: '18:00:00', to: '22:00:00' })).toEqual({
      from: '18:00',
      to: '22:00',
    })
  })
})
