import { describe, expect, it } from 'vitest'
import { recordLabel } from './trendLabels'

describe('recordLabel', () => {
  it('shows draws only when there are some', () => {
    expect(recordLabel({ cumulativeWins: 1, cumulativeLosses: 1, cumulativeDraws: 1 })).toBe(
      'wygrane 1, remisy 1, przegrane 1',
    )
    expect(recordLabel({ cumulativeWins: 2, cumulativeLosses: 1, cumulativeDraws: 0 })).toBe(
      'wygrane 2, przegrane 1',
    )
  })
})
