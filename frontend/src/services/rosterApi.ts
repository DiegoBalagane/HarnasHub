import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

/** Access level inside HarnasHub — controls what a member may see and edit; `Guest` awaits a Manager's approval. Independent of `isCoach`. */
export type AccessLevel = 'Guest' | 'Player' | 'Manager'

/** In-game role a player fills in the team's setup, unrelated to the access level. */
export type TeamRole = 'IGL' | 'EntryFragger' | 'Support' | 'AWPer' | 'Lurker' | 'Rifler' | 'Bambik'

/** Where a player sits in the roster: the starting five, the bench, or a temporary stand-in (never shown in the availability calendar). */
export type RosterSlot = 'Main' | 'Bench' | 'StandIn'

/** Self-chosen map-radar pin colour, only settable by Main-roster players. */
export type PinColor = 'Orange' | 'Yellow' | 'Purple' | 'Green' | 'Blue'

export interface TeamMember {
  id: string
  displayName: string
  role: AccessLevel
  /** Whether this member is tagged as the team's Coach, independent of access level. */
  isCoach: boolean
  avatarUrl: string | null
  teamRole: TeamRole | null
  rosterSlot: RosterSlot | null
  pinColor: PinColor | null
  /** Self-chosen single character shown on the member's map-radar pin, settable by anyone; falls back to their initials when unset. */
  pinMark: string | null
  inGameNickname: string | null
  /** SteamID64 of the linked account, used to match this player to a CS2 demo's participants when importing stats.
   * A string, not a number — it exceeds Number.MAX_SAFE_INTEGER and would lose precision as a JS number. */
  steamId64: string | null
  /** When Steam itself confirmed the account; null for a manual or older entry. */
  steamLinkedAtUtc: string | null
  /** Backup in-game roles alongside the primary one, e.g. "second AWPer". */
  secondaryTeamRoles: TeamRole[]
  /** Whether the player appears in team stats (leaderboard, opponent report, rankings); hiding never deletes data. */
  showInStats: boolean
  /** Whether the player appears in the availability calendar, daily lists and their counts; hiding never deletes data. */
  showInCalendar: boolean
  /** Manual FACEIT nickname used when the SteamID64 is not linked to a FACEIT account; null when unset. */
  faceitNickname: string | null
}

export const rosterApi = {
  getRoster: () => apiClient.get<TeamMember[]>(API_ENDPOINTS.roster.list),
  updateRole: (userId: string, role: AccessLevel) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.role(userId), { role }),
  /** Manager only; toggles whether a member is tagged as the team's Coach, independent of access level. */
  updateIsCoach: (userId: string, isCoach: boolean) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.isCoach(userId), { isCoach }),
  updateTeamRole: (userId: string, teamRole: TeamRole | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.teamRole(userId), { teamRole }),
  updateRosterSlot: (userId: string, rosterSlot: RosterSlot | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.rosterSlot(userId), { rosterSlot }),
  /** Replaces the full set of secondary roles for that member. */
  updateSecondaryTeamRoles: (userId: string, teamRoles: TeamRole[]) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.secondaryTeamRoles(userId), { teamRoles }),
  /** A null/blank nickname clears it back to the Discord name. */
  updateMyNickname: (nickname: string | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.myNickname, { nickname }),
  /** Rejected server-side unless the caller is on the Main roster; a null value clears it. */
  updateMyPinColor: (pinColor: PinColor | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.myPinColor, { pinColor }),
  /** Manager only; rejected server-side unless the target member is on the Main roster; a null value clears it. */
  updatePinColor: (userId: string, pinColor: PinColor | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.pinColor(userId), { pinColor }),
  /** Open to every roster member; a null/blank value clears it back to auto-generated initials. */
  updateMyPinMark: (pinMark: string | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.myPinMark, { pinMark }),
  /** Disconnects the caller's Steam account; saved statistics stay. */
  unlinkMySteam: (previousBelongedToMember = false) =>
    apiClient.delete<TeamMember>(
      `${API_ENDPOINTS.roster.mySteamId64}${previousBelongedToMember ? '?previousBelongedToMember=true' : ''}`,
    ),
  /** Manager only — sets a team member's SteamID64 on their behalf; a null/blank value clears it. */
  updateSteamId64: (userId: string, steamId64: string | null, previousBelongedToMember = false) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.steamId64(userId), {
      steamId64,
      previousBelongedToMember,
    }),
  /** Manager only; sets whether a member appears in team stats and in the availability calendar (data is kept). */
  updateVisibility: (userId: string, showInStats: boolean, showInCalendar: boolean) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.visibility(userId), { showInStats, showInCalendar }),
  /** Manager only; sets (or, with null, clears) a member's manual FACEIT nickname. */
  updateFaceitNickname: (userId: string, nickname: string | null) =>
    apiClient.patch<TeamMember>(API_ENDPOINTS.roster.faceitNickname(userId), { nickname }),
  /** Manager only; looks up the FACEIT nickname behind the member's SteamID64 without saving it. */
  findFaceitNickname: (userId: string) =>
    apiClient.get<{ nickname: string }>(API_ENDPOINTS.roster.faceitLookup(userId)),
  /** Manager only; permanently deletes the account and its personal data. Team artifacts they created are kept. */
  deleteMember: (userId: string) => apiClient.delete<void>(API_ENDPOINTS.roster.byId(userId)),
}
