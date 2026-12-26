import { useMatchTimeline } from '../hooks/useMatchAnalysis'

interface TimelineWarningProps {
  matchResultId: string
  /** What the save that just happened reported about the rounds it could not keep. */
  message: string
}

/** Warns that a just-saved match has no rounds, until a demo attached afterwards gives it a timeline. */
export function TimelineWarning({ matchResultId, message }: TimelineWarningProps) {
  const { data: timeline } = useMatchTimeline(matchResultId)

  if (timeline) return null

  return (
    <p role="alert" className="rounded-xl bg-surface-raised p-3 text-sm text-warning-300">
      {message}
    </p>
  )
}
