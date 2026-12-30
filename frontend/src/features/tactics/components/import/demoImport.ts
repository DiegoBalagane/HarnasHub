import type { DemoNade, DemoNadeRound, ImportedNadeInput } from '../../../../services/tacticsApi'
import type { MapSide } from '../../../../services/mapStrategyApi'

/** All grenades of one player within a round/side, for the grouped selection list. */
export interface ThrowerGroup {
  /** Stable identity — SteamID64 when known, else the nick. */
  key: string
  throwerName: string
  grenades: DemoNade[]
}

/** The most throws one tactic holds. */
export const MAX_IMPORTED_GRENADES = 40

/** Seconds as "m:ss", e.g. 14.7 → "0:14" — same format the backend uses in point descriptions. */
export function formatRoundTime(seconds: number): string {
  const whole = Math.max(0, Math.floor(seconds))
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`
}

const MAX_ROUND_SECOND = 200

/** The other way round: "1:05" or "65" as seconds, up to the longest round; null for anything else. */
export function parseRoundTime(text: string): number | null {
  const match = /^\s*(?:(\d{1,2}):)?(\d{1,3})\s*$/.exec(text)
  if (!match) return null
  const seconds = Number(match[1] ?? 0) * 60 + Number(match[2])
  return seconds <= MAX_ROUND_SECOND ? seconds : null
}

/** Grenades thrown by the given side in a round, in throw order. */
export function grenadesForSide(round: DemoNadeRound | undefined, side: MapSide): DemoNade[] {
  return (round?.grenades ?? []).filter((grenade) => grenade.side === side)
}

/** Groups grenades by thrower (keeping throw order inside each group), players sorted by name. */
export function groupByThrower(grenades: DemoNade[]): ThrowerGroup[] {
  const groups = new Map<string, DemoNade[]>()
  for (const grenade of grenades) {
    const key = grenade.throwerSteamId ?? grenade.throwerName
    groups.set(key, [...(groups.get(key) ?? []), grenade])
  }

  return [...groups.entries()]
    .map(([key, list]) => ({ key, throwerName: list[0].throwerName, grenades: list }))
    .sort((a, b) => a.throwerName.localeCompare(b.throwerName))
}

/** Converts the selected grenades into the import payload shape. */
export function toImportInputs(grenades: DemoNade[], selectedIds: ReadonlySet<number>): ImportedNadeInput[] {
  return grenades
    .filter((grenade) => selectedIds.has(grenade.id))
    .map(({ type, throwerName, throwX, throwY, landX, landY, secondsIntoRound }) => ({
      type,
      throwerName,
      throwX,
      throwY,
      landX,
      landY,
      secondsIntoRound,
    }))
}
