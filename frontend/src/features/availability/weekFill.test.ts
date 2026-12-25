import { describe, expect, it } from 'vitest'
import { makeMember, testToday } from './availabilityTestData'
import { allAvailable, asLastWeek } from './weekFill'
import { addDaysIso, buildWeekDates } from './weekDates'

const dates = buildWeekDates(testToday)

describe('week shortcuts', () => {
  it('marks every day but vacations and days already available', () => {
    const member = makeMember('me', 'Ja', {
      overrides: {
        [dates[0]]: { status: 'Available' },
        [dates[1]]: { isVacation: true, status: 'Off' },
      },
    })

    expect(allAvailable(member, dates).map((payload) => payload.date)).toEqual(dates.slice(2))
  })

  it('copies declared days of the previous week onto the same weekdays', () => {
    const previous = makeMember('me', 'Ja')
    previous.days = [
      {
        date: addDaysIso(dates[2], -7),
        status: 'PartiallyAvailable',
        from: '18:00:00',
        to: '21:00:00',
        isVacation: false,
        note: 'po pracy',
      },
    ]

    expect(asLastWeek(makeMember('me', 'Ja'), previous, dates)).toEqual([
      {
        date: dates[2],
        status: 'PartiallyAvailable',
        availableFromLocal: '18:00',
        availableToLocal: '21:00',
        note: 'po pracy',
      },
    ])
  })
})
