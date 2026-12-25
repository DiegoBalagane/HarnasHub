export type RosterSection = 'Main' | 'Bench'

const sectionRank: Record<RosterSection, number> = { Main: 0, Bench: 1 }

/** Main five or bench. Shared by the weekly calendar and the dashboard so both group members the same way. */
export function sectionOf(member: { rosterSlot: string | null }): RosterSection {
  return member.rosterSlot === 'Main' ? 'Main' : 'Bench'
}

/** Compares two members by roster section (Main → Bench), for use as a `sort` comparator's first tiebreak. */
export function compareSections(
  left: { rosterSlot: string | null },
  right: { rosterSlot: string | null },
): number {
  return sectionRank[sectionOf(left)] - sectionRank[sectionOf(right)]
}
