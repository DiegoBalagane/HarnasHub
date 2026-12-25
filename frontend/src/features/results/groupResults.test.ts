import { describe, expect, it } from 'vitest'
import type { MatchResult } from '../../services/resultsApi'
import { filterFromParams, filterResults, groupResults } from './groupResults'

function result(patch: Partial<MatchResult>): MatchResult {
  return {
    id: '1',
    opponent: 'X',
    ourScore: 13,
    opponentScore: 7,
    mapName: 'Mirage',
    playedAtUtc: '2026-10-01T18:00:00Z',
    category: 'Scrimmage',
    ...patch,
  } as MatchResult
}

describe('result list grouping and filtering', () => {
  it('ignores an unknown category from the URL', () => {
    expect(filterFromParams(new URLSearchParams('category=Nope&map=Nuke'))).toEqual({
      map: 'Nuke',
      category: '',
    })
  })

  it('filters by map and category together', () => {
    const results = [result({ id: 'a' }), result({ id: 'b', mapName: 'Nuke' })]
    expect(filterResults(results, { map: 'Nuke', category: 'Scrimmage' }).map((r) => r.id)).toEqual(['b'])
    expect(filterResults(results, { map: 'Nuke', category: 'League' })).toEqual([])
  })

  it('puts the group with the newest match first', () => {
    const groups = groupResults([
      result({ category: 'Tournament', tournamentId: 't', tournamentName: 'Puchar' }),
      result({ id: '2', playedAtUtc: '2026-09-01T18:00:00Z' }),
    ])
    expect(groups.map((group) => group.label)).toEqual(['Puchar', 'Sparing'])
  })
})
