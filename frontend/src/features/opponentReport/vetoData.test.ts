import { describe, expect, it } from 'vitest'
import { ourMatch, report } from './opponentDemo.fixtures'
import { hasOpponentData, hasVetoData } from './vetoData'

describe('hasVetoData', () => {
  it('is false when nothing is known about their maps', () => {
    expect(hasVetoData(report(), { recordedOpponentVetoes: 0 }, [ourMatch({ mapName: null })])).toBe(false)
    expect(hasVetoData(report(), undefined, [])).toBe(false)
  })

  it('accepts FACEIT data, a recorded veto or a match with its map', () => {
    expect(hasVetoData(report({ theirSoloGames: 3 }), undefined, [])).toBe(true)
    expect(hasVetoData(report(), { recordedOpponentVetoes: 1 }, [])).toBe(true)
    expect(hasVetoData(report(), undefined, [ourMatch()])).toBe(true)
  })

  it('counts team and solo games as FACEIT data', () => {
    expect(hasOpponentData(report({ theirTeamGames: 1 }))).toBe(true)
    expect(hasOpponentData(report())).toBe(false)
  })
})
