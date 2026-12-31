import { describe, expect, it } from 'vitest'
import { makeMember, testToday } from './availabilityTestData'
import { allAvailable } from './weekFill'
import { buildWeekDates } from './weekDates'

const dates = buildWeekDates(testToday)

describe('allAvailable', () => {
  it('marks every day but vacations and days already available', () => {
    const member = makeMember('me', 'Ja', {
      overrides: {
        [dates[0]]: { status: 'Available' },
        [dates[1]]: { isVacation: true, status: 'Off' },
      },
    })

    expect(allAvailable(member, dates).map((payload) => payload.date)).toEqual(dates.slice(2))
  })
})
