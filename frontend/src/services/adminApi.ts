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

/** Which optional integrations are configured on this deployment — flags only, never the secret values. */
export interface AdminStatus {
  faceitApiKeyConfigured: boolean
  faceitDownloadsTokenConfigured: boolean
  s3Configured: boolean
  discordWebhookConfigured: boolean
  frontendBaseUrlConfigured: boolean
  discordChannels: DiscordChannelsStatus
  steamOpenIdConfigured: boolean
}

export const adminApi = {
  /** Manager only. */
  getStatus: () => apiClient.get<AdminStatus>(API_ENDPOINTS.admin.status),
  /** Posts a test message to the channel; fails when Discord rejects it. Manager only. */
  sendDiscordTest: (channel: DiscordChannel) =>
    apiClient.post<void>(API_ENDPOINTS.admin.discordTest, { channel }),
}
