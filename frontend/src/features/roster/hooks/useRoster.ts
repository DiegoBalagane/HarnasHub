import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  rosterApi,
  type AccessLevel,
  type PinColor,
  type RosterSlot,
  type TeamRole,
} from '../../../services/rosterApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'

/** Fetches the team roster; cached and deduped across every component that mounts it. */
export function useRoster(enabled = true) {
  return useQuery({
    queryKey: ['roster'],
    queryFn: rosterApi.getRoster,
    enabled,
  })
}

/** Changes a team member's access level (Manager only) and refreshes the roster. */
export function useUpdateRole() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, role }: { userId: string; role: AccessLevel }) =>
      rosterApi.updateRole(userId, role),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}

/** Toggles whether a team member is tagged as the team's Coach (Manager only), independent of access level. */
export function useSetIsCoach() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, isCoach }: { userId: string; isCoach: boolean }) =>
      rosterApi.updateIsCoach(userId, isCoach),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}

/** Assigns (or clears) a team member's in-game role — Coach/Manager only — and refreshes the roster. */
export function useUpdateTeamRole() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, teamRole }: { userId: string; teamRole: TeamRole | null }) =>
      rosterApi.updateTeamRole(userId, teamRole),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}

/** Assigns (or clears) a team member's roster slot (Main/Bench/StandIn) — Coach/Manager only — and refreshes the roster and calendar. */
export function useUpdateRosterSlot() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, rosterSlot }: { userId: string; rosterSlot: RosterSlot | null }) =>
      rosterApi.updateRosterSlot(userId, rosterSlot),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
      queryClient.invalidateQueries({ queryKey: ['availability'] })
    },
  })
}

/** Replaces a team member's full set of secondary (backup) in-game roles — Coach/Manager only — and refreshes the roster. */
export function useUpdateSecondaryTeamRoles() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, teamRoles }: { userId: string; teamRoles: TeamRole[] }) =>
      rosterApi.updateSecondaryTeamRoles(userId, teamRoles),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}

/** Saves (or clears) the caller's own map-radar pin colour — rejected server-side unless they're on the Main roster. */
export function useUpdateOwnPinColor() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (pinColor: PinColor | null) => rosterApi.updateMyPinColor(pinColor),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
      queryClient.invalidateQueries({ queryKey: ['map-strategy'] })
    },
  })
}

/** Manager-only: saves (or clears) any Main-roster member's map-radar pin colour, and refreshes the roster. */
export function useUpdatePinColor() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, pinColor }: { userId: string; pinColor: PinColor | null }) =>
      rosterApi.updatePinColor(userId, pinColor),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
      queryClient.invalidateQueries({ queryKey: ['map-strategy'] })
    },
  })
}

/** Saves (or clears) the caller's own map-radar pin mark — open to every roster member. */
export function useUpdateOwnPinMark() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (pinMark: string | null) => rosterApi.updateMyPinMark(pinMark),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
      queryClient.invalidateQueries({ queryKey: ['map-strategy'] })
    },
  })
}

/** Manager-only: saves (or clears) any team member's SteamID64 on their behalf, and refreshes the roster. */
export function useUpdateSteamId64() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      userId,
      steamId64,
      previousBelongedToMember,
    }: {
      userId: string
      steamId64: string | null
      previousBelongedToMember?: boolean
    }) => rosterApi.updateSteamId64(userId, steamId64, previousBelongedToMember),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}

/** Manager-only: shows or hides a member in team stats and the availability calendar; refreshes every view that lists players. */
export function useSetVisibility() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      userId,
      showInStats,
      showInCalendar,
    }: {
      userId: string
      showInStats: boolean
      showInCalendar: boolean
    }) => rosterApi.updateVisibility(userId, showInStats, showInCalendar),
    onSuccess: () => {
      for (const key of ['roster', 'availability', 'dashboard', 'stats', 'opponent-report']) {
        queryClient.invalidateQueries({ queryKey: [key] })
      }
    },
  })
}

/** Manager-only: saves (or clears) a member's manual FACEIT nickname; refreshes the roster and opponent reports. */
export function useSetFaceitNickname() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, nickname }: { userId: string; nickname: string | null }) =>
      rosterApi.updateFaceitNickname(userId, nickname),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
      queryClient.invalidateQueries({ queryKey: ['opponent-report'] })
    },
  })
}

/** Manager-only: proposes the FACEIT nickname found by the member's SteamID64. */
export function useFindFaceitNickname() {
  return useMutation({ mutationFn: (userId: string) => rosterApi.findFaceitNickname(userId) })
}

/** Permanently deletes a team member's account and personal data (Manager only); refreshes every view that could lose a row. */
export function useDeleteMember() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (userId: string) => rosterApi.deleteMember(userId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roster'] })
      queryClient.invalidateQueries({ queryKey: ['availability'] })
      queryClient.invalidateQueries({ queryKey: ['map-strategy'] })
      queryClient.invalidateQueries({ queryKey: ['tasks'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Saves the caller's own in-game nickname and mirrors it into the session store. */
export function useUpdateOwnNickname() {
  const queryClient = useQueryClient()
  const setInGameNickname = useAuthStore((state) => state.setInGameNickname)

  return useMutation({
    mutationFn: (nickname: string | null) => rosterApi.updateMyNickname(nickname),
    onSuccess: (member) => {
      setInGameNickname(member.inGameNickname)
      queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}
