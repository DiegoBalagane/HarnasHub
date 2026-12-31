import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type VoiceRecordingState = 'Recording' | 'Finalizing' | 'Ready' | 'Failed'

export interface VoiceChannel {
  id: string
  name: string
  /** People on the channel right now, bots not counted. */
  membersOnChannel: number
}

export interface VoiceStatus {
  isConfigured: boolean
  isConnected: boolean
  /** Why the bot cannot record; only the staff get it. */
  problem: string | null
  recording: { id: string; channelName: string; startedAtUtc: string } | null
  channels: VoiceChannel[]
  hasRecordings: boolean
}

export interface VoiceRecording {
  id: string
  channelName: string
  startedAtUtc: string
  endedAtUtc: string | null
  status: VoiceRecordingState
  opponent: string | null
  keepForever: boolean
  /** When the files disappear; null while running or when kept. */
  expiresAtUtc: string | null
  hasQualityIssues: boolean
  linkedMatchIds: string[]
  people: string[]
}

export interface VoiceTrack {
  id: string
  speakerId: string
  name: string
  discordName: string
  userId: string | null
  /** Nobody said who it is and there is no account for it. */
  isUnknown: boolean
  /** Named for this recording only. */
  hasOwnChoice: boolean
  /** Named for every recording. */
  hasSpeakerChoice: boolean
  /** Recorded from the caller's own Discord account. */
  isMine: boolean
  url: string | null
  urlExpiresAtUtc: string | null
  durationMs: number
  /** Pairs [startMs, endMs]. */
  speech: number[]
}

export interface VoiceRecordingDetails {
  recording: VoiceRecording
  /** Pairs [startMs, endMs] during which the bot was away. */
  gaps: number[]
  tracks: VoiceTrack[]
}

/** Who a voice is: a team member or a typed name; both null restores the automatic name. */
export interface VoiceAssignment {
  userId: string | null
  alias: string | null
}

export const voiceApi = {
  getStatus: () => apiClient.get<VoiceStatus>(API_ENDPOINTS.voice.status),
  getRecordings: (matchResultId?: string) =>
    apiClient.get<VoiceRecording[]>(
      matchResultId
        ? `${API_ENDPOINTS.voice.recordings}?matchResultId=${encodeURIComponent(matchResultId)}`
        : API_ENDPOINTS.voice.recordings,
    ),
  getRecording: (id: string) => apiClient.get<VoiceRecordingDetails>(API_ENDPOINTS.voice.recordingById(id)),
  /** Coach/Manager only, like every change below except removing one's own voice. */
  start: (channelId: string) => apiClient.post<{ id: string }>(API_ENDPOINTS.voice.recordings, { channelId }),
  stop: () => apiClient.post<void>(API_ENDPOINTS.voice.stop, {}),
  update: (id: string, patch: { keepForever?: boolean; linkedMatchIds?: string[] }) =>
    apiClient.patch<void>(API_ENDPOINTS.voice.recordingById(id), patch),
  remove: (id: string) => apiClient.delete<void>(API_ENDPOINTS.voice.recordingById(id)),
  removeTrack: (id: string) => apiClient.delete<void>(API_ENDPOINTS.voice.trackById(id)),
  removeMyTracks: () => apiClient.delete<{ deleted: number }>(API_ENDPOINTS.voice.myTracks),
  /** For this recording only. */
  nameTrack: (id: string, assignment: VoiceAssignment) =>
    apiClient.patch<void>(API_ENDPOINTS.voice.trackById(id), assignment),
  /** For every recording of this Discord account. */
  nameSpeaker: (id: string, assignment: VoiceAssignment) =>
    apiClient.patch<void>(API_ENDPOINTS.voice.speakerById(id), assignment),
}
