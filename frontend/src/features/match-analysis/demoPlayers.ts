import type { MatchTimeline } from '../../services/matchAnalysisApi'

/** A participant of a demo, identified by Steam account. */
export interface DemoPlayer {
  steamId64: string
  name: string
}

/** Everyone who killed or died in the timeline, once each, sorted by nickname. */
export function timelinePlayers(timeline: MatchTimeline): DemoPlayer[] {
  const players = new Map<string, string>()
  for (const round of timeline.rounds) {
    for (const kill of round.kills) {
      if (kill.killerSteamId64 && kill.killerName) players.set(kill.killerSteamId64, kill.killerName)
      players.set(kill.victimSteamId64, kill.victimName)
    }
  }
  return [...players]
    .map(([steamId64, name]) => ({ steamId64, name }))
    .sort((a, b) => a.name.localeCompare(b.name))
}
