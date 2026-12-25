import { describe, expect, it } from 'vitest'
import { attendanceLabel, soonLabel } from './today'

const now = new Date('2026-10-07T12:00:00Z')

describe('today helpers', () => {
  it('words the distance to an event within two days', () => {
    expect(soonLabel('2026-10-07T13:00:00Z', now)).toBe('za godzinę')
    expect(soonLabel('2026-10-07T17:00:00Z', now)).toBe('za 5 godzin')
    expect(soonLabel('2026-10-08T10:00:00Z', now)).toBe('za 22 godziny')
    expect(soonLabel('2026-10-09T12:00:00Z', now)).toBeNull()
    expect(soonLabel('2026-10-07T11:00:00Z', now)).toBeNull()
  })

  it('says it plainly when nobody was late', () => {
    expect(attendanceLabel(0, 0)).toBe('Bez spóźnień przez 30 dni')
    expect(attendanceLabel(2, 1)).toContain('spóźnienia 2')
  })
})
