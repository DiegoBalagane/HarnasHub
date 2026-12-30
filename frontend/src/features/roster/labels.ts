import type { AccessLevel, PinColor, RosterSlot, TeamMember, TeamRole } from '../../services/rosterApi'

/** Polish labels for the access-level shown next to every member; independent of the Coach tag (see `isCoachLabel`). */
export const accessLevelLabels: Record<AccessLevel, string> = {
  Guest: 'Gość',
  Player: 'Zawodnik',
  Manager: 'Manager',
}

/** Polish label for the independent "is this member the team's Coach" toggle. */
export const isCoachLabel = 'Trener'

/** Tooltip text explaining each access level, shown on hover in the roster's permission select. */
export const accessLevelDescriptions: Record<AccessLevel, string> = {
  Guest: 'Konto czeka na przydzielenie roli — brak dostępu do danych drużyny.',
  Player: 'Widzi skład, kalendarz i mapy; nie zarządza uprawnieniami ani składem innych.',
  Manager: 'Pełny dostęp: zarządza uprawnieniami, składem, kalendarzem i rolą Trenera.',
}

/** Tooltip text for the Coach toggle, shown regardless of the member's access level. */
export const isCoachDescription =
  'Układa skład, role w grze i taktykę — niezależnie od poziomu uprawnień (Zawodnik lub Manager może być Trenerem).'

/** Polish labels for the in-game role a player fills in the team's setup. */
export const teamRoleLabels: Record<TeamRole, string> = {
  IGL: 'IGL',
  EntryFragger: 'Entry fragger',
  Support: 'Support',
  AWPer: 'AWPer',
  Lurker: 'Lurker',
  Rifler: 'Rifler',
  Bambik: 'Bambik',
}

/** Polish labels for where a player sits in the roster. */
export const rosterSlotLabels: Record<RosterSlot, string> = {
  Main: 'Główny skład',
  Bench: 'Ławka',
  StandIn: 'Ławka',
}

/** Whether the member plays matches: not a Guest, and not a coach outside the main five. */
export function playsMatches(member: Pick<TeamMember, 'role' | 'rosterSlot' | 'isCoach'>): boolean {
  return member.role !== 'Guest' && (!member.isCoach || member.rosterSlot === 'Main')
}

/** Roster badge text: anyone outside the main five sits on the bench; Guests and a coach outside the five get none. */
export function squadLabel(member: Pick<TeamMember, 'role' | 'rosterSlot' | 'isCoach'>): string | null {
  if (member.role === 'Guest') return null
  if (member.rosterSlot === 'Main') return rosterSlotLabels.Main
  return member.isCoach ? null : rosterSlotLabels.Bench
}

/** Polish labels for the map-radar pin colour a member can pick. */
export const pinColorLabels: Record<PinColor, string> = {
  Orange: 'Pomarańczowy',
  Yellow: 'Żółty',
  Purple: 'Fioletowy',
  Green: 'Zielony',
  Blue: 'Niebieski',
}

/** Selectable pin colours, in the order they appear as swatches. */
export const pinColors: PinColor[] = ['Orange', 'Yellow', 'Purple', 'Green', 'Blue']

/** Tailwind background class for each pin colour, used both for the settings swatches and the radar pin itself. */
export const pinColorSwatch: Record<PinColor, string> = {
  Orange: 'bg-orange-500',
  Yellow: 'bg-yellow-400',
  Purple: 'bg-status-vacation',
  Green: 'bg-green-500',
  Blue: 'bg-blue-500',
}

/** Selectable access levels, in the order they appear in the roster dropdown. */
export const accessLevels: AccessLevel[] = ['Guest', 'Player', 'Manager']

/** Selectable in-game roles, in the order they appear in the roster dropdown. */
export const teamRoles: TeamRole[] = ['IGL', 'EntryFragger', 'Support', 'AWPer', 'Lurker', 'Rifler', 'Bambik']
