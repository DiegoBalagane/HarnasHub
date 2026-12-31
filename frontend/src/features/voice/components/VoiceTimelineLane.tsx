import { lanePath, type Span } from '../timeline'

interface VoiceTimelineLaneProps {
  speech: Span[]
  gaps: Span[]
  totalMs: number
  /** Where the playback is, from 0 to 1. */
  progress: number
  onSeek: (seconds: number) => void
}

/** "Who spoke when" of one person: blocks of speech, grey where the bot was away. A tap moves everybody there; the
 * keyboard uses the slider above. */
export function VoiceTimelineLane({ speech, gaps, totalMs, progress, onSeek }: VoiceTimelineLaneProps) {
  return (
    <div
      aria-hidden="true"
      className="relative h-8 w-full min-w-0 cursor-pointer touch-manipulation overflow-hidden rounded-md bg-surface-raised"
      onClick={(event) => {
        const box = event.currentTarget.getBoundingClientRect()
        if (box.width > 0) onSeek(((event.clientX - box.left) / box.width) * (totalMs / 1000))
      }}
    >
      <svg viewBox={`0 0 ${totalMs} 1`} preserveAspectRatio="none" className="absolute inset-0 h-full w-full">
        {gaps.map(([start, end]) => (
          <rect key={start} x={start} y={0} width={end - start} height={1} className="fill-text-subtle/40">
            <title>Bot był rozłączony</title>
          </rect>
        ))}
        <path d={lanePath(speech)} className="fill-primary-500" />
      </svg>
      <div
        className="pointer-events-none absolute inset-y-0 w-0.5 bg-text"
        style={{ left: `${Math.min(1, Math.max(0, progress)) * 100}%` }}
      />
    </div>
  )
}
