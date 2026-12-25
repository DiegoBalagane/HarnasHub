import { describe, expect, it } from 'vitest'
import type { MatchTimeline } from '../../services/matchAnalysisApi'
import { timelinePlayers } from './demoPlayers'

describe('timelinePlayers', () => {
  it('lists every participant once, without the world', () => {
    const timeline = {
      rounds: [
        {
          kills: [
            { killerSteamId64: '2', killerName: 'Zed', victimSteamId64: '1', victimName: 'Ann' },
            { killerSteamId64: null, killerName: null, victimSteamId64: '2', victimName: 'Zed' },
          ],
        },
      ],
    } as unknown as MatchTimeline

    expect(timelinePlayers(timeline)).toEqual([
      { steamId64: '1', name: 'Ann' },
      { steamId64: '2', name: 'Zed' },
    ])
  })
})
