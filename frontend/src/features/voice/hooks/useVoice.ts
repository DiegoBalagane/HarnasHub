import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '../../../components/ui/toastStore'
import { voiceApi, type VoiceAssignment, type VoiceTrack } from '../../../services/voiceApi'

/** Every voice query starts with this, so one server signal refreshes them all. */
export const VOICE_KEY = 'voice'

const CHANNEL_REFRESH_MS = 15_000

/** What the bot is doing and whether there is anything to show. `watchChannels` also follows who sits where, which
 * the server does not announce. */
export function useVoiceStatus({ watchChannels = false } = {}) {
  return useQuery({
    queryKey: [VOICE_KEY, 'status'],
    queryFn: voiceApi.getStatus,
    refetchInterval: watchChannels ? CHANNEL_REFRESH_MS : false,
  })
}

/** All recordings, or those of one match. */
export function useVoiceRecordings(matchResultId?: string) {
  return useQuery({
    queryKey: [VOICE_KEY, 'list', matchResultId ?? 'all'],
    queryFn: () => voiceApi.getRecordings(matchResultId),
  })
}

/** One recording with its tracks and file addresses. */
export function useVoiceRecording(id: string) {
  return useQuery({
    queryKey: [VOICE_KEY, 'recording', id],
    queryFn: () => voiceApi.getRecording(id),
  })
}

/** A change on the server: failures become a toast, and the voice queries are read again either way. */
function useVoiceMutation<TVariables, TResult>(mutationFn: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn,
    onError: (error: Error) => toast(error.message, { tone: 'error' }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [VOICE_KEY] }),
  })
}

export const useStartRecording = () => useVoiceMutation(voiceApi.start)
export const useStopRecording = () => useVoiceMutation<void, void>(() => voiceApi.stop())
export const useUpdateRecording = () =>
  useVoiceMutation(({ id, ...patch }: { id: string; keepForever?: boolean; linkedMatchIds?: string[] }) =>
    voiceApi.update(id, patch),
  )
export const useDeleteRecording = () => useVoiceMutation(voiceApi.remove)
export const useDeleteTrack = () => useVoiceMutation(voiceApi.removeTrack)
export const useDeleteMyTracks = () =>
  useVoiceMutation<void, { deleted: number }>(() => voiceApi.removeMyTracks())

/** The "who is this?" answer: for every recording (also replacing a one-off name here) or for this one only. */
export const useNameVoice = () =>
  useVoiceMutation(
    async ({
      track,
      assignment,
      always,
    }: {
      track: VoiceTrack
      assignment: VoiceAssignment
      always: boolean
    }) => {
      if (!always) return voiceApi.nameTrack(track.id, assignment)

      await voiceApi.nameSpeaker(track.speakerId, assignment)
      if (track.hasOwnChoice) await voiceApi.nameTrack(track.id, { userId: null, alias: null })
    },
  )

/** Drops every hand-made name of this voice. */
export const useRestoreVoiceName = () =>
  useVoiceMutation(async (track: VoiceTrack) => {
    const automatic = { userId: null, alias: null }
    if (track.hasOwnChoice) await voiceApi.nameTrack(track.id, automatic)
    if (track.hasSpeakerChoice) await voiceApi.nameSpeaker(track.speakerId, automatic)
  })
