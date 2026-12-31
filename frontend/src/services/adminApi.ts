import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

/** Per-channel Discord webhook flags (true when the channel has its own webhook or the Discord__WebhookUrl fallback). */
export interface DiscordChannelsStatus {
  announcements: boolean
  matchSchedule: boolean
  demoReview: boolean
  opponentScouting: boolean
}

/** A Discord notification channel as the API names it. */
export type DiscordChannel = 'Announcements' | 'MatchSchedule' | 'DemoReview' | 'OpponentScouting'

/** Whether the file bucket is provably this environment's own; cleanup runs only for 'Owned'. */
export type StorageOwnership =
  'NotConfigured' | 'Owned' | 'SharedBucket' | 'UnknownFiles' | 'RestoredDatabase' | 'Unverified'

/** The newest voice recording and how it went. */
export interface LastVoiceRecording {
  startedAtUtc: string
  endedAtUtc: string | null
  status: 'Recording' | 'Finalizing' | 'Ready' | 'Failed'
  endReason: 'Manual' | 'ChannelEmpty' | 'TimeLimit' | 'Kicked' | 'Error' | null
  people: number
  packets: number
  lostPackets: number
  hasQualityIssues: boolean
}

/** State of the Discord recording bot; `problem` says in plain words why it cannot record. */
export interface VoiceRecordingStatus {
  isConfigured: boolean
  isConnected: boolean
  problem: string | null
  lastRecording: LastVoiceRecording | null
}

/** One stored stat row whose numbers differ from what the match's demo gives. */
export interface RecalculatedStat {
  matchResultId: string
  statId: string
  playerName: string
  oldKast: number | null
  newKast: number
  oldRating: number
  newRating: number
  oldKills: number
  newKills: number
  oldDeaths: number
  newDeaths: number
  oldAssists: number | null
  newAssists: number
  oldEntryKills: number | null
  newEntryKills: number
  oldEntryDeaths: number | null
  newEntryDeaths: number
}

/** A match or a single row the recalculation left untouched, and why. */
export interface SkippedRecalculation {
  matchResultId: string
  statId: string | null
  playerName: string | null
  reason: string
}

/** Outcome of a recalculation run; a preview when `applied` is false. */
export interface RecalculationReport {
  applied: boolean
  matchesChecked: number
  changes: RecalculatedStat[]
  skipped: SkippedRecalculation[]
  matches: { matchResultId: string; opponent: string; playedAtUtc: string }[]
}

/** Which optional integrations are configured on this deployment — flags only, never the secret values. */
export interface AdminStatus {
  faceitApiKeyConfigured: boolean
  faceitDownloadsTokenConfigured: boolean
  s3Configured: boolean
  discordWebhookConfigured: boolean
  frontendBaseUrlConfigured: boolean
  discordChannels: DiscordChannelsStatus
  steamOpenIdConfigured: boolean
  storageOwnership?: StorageOwnership
  voiceRecording?: VoiceRecordingStatus | null
}

export const adminApi = {
  /** Manager only. */
  getStatus: () => apiClient.get<AdminStatus>(API_ENDPOINTS.admin.status),
  /** Declares the file bucket this environment's own. Manager only. */
  claimStorage: () => apiClient.post<void>(API_ENDPOINTS.admin.storageClaim, {}),
  /** Recounts demo statistics; writes nothing unless `apply` is true. Manager only. */
  recalculateStats: (apply: boolean) =>
    apiClient.post<RecalculationReport>(`${API_ENDPOINTS.admin.statsRecalculate}?apply=${apply}`, {}),
  /** Posts a test message to the channel; fails when Discord rejects it. Manager only. */
  sendDiscordTest: (channel: DiscordChannel) =>
    apiClient.post<void>(API_ENDPOINTS.admin.discordTest, { channel }),
}
