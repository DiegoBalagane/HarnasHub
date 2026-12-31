import type { VoiceRecording } from '../../services/voiceApi'

const dateTime = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })

/** When the recording started, in the reader's own time. */
export function startedLabel(startedAtUtc: string): string {
  return dateTime.format(new Date(startedAtUtc))
}

/** "Zniknie za 5 dni", or null for a kept or still running recording. */
export function expiryLabel(recording: VoiceRecording, now = Date.now()): string | null {
  if (!recording.expiresAtUtc) return null
  const days = Math.ceil((new Date(recording.expiresAtUtc).getTime() - now) / 86_400_000)
  if (days <= 0) return 'Zniknie dzisiaj'
  return days === 1 ? 'Zniknie za 1 dzień' : `Zniknie za ${days} dni`
}
