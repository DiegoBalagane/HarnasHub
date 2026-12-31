import { useState } from 'react'
import type { VoiceRecording } from '../../../services/voiceApi'
import { RecordingCard } from './RecordingCard'

/** Recordings with at most one opened, so only one set of voices is loaded and playing. */
export function RecordingList({ recordings }: { recordings: VoiceRecording[] }) {
  const [openId, setOpenId] = useState<string | null>(null)

  return (
    <ul className="flex min-w-0 flex-col gap-3">
      {recordings.map((recording) => (
        <RecordingCard
          key={recording.id}
          recording={recording}
          isOpen={openId === recording.id}
          onToggle={() => setOpenId((current) => (current === recording.id ? null : recording.id))}
        />
      ))}
    </ul>
  )
}
