import { memo } from 'react'
import { REPLAY_SETTINGS } from '../../../constants'
import { formatRoundTime } from '../labels'
import { Icon } from '../../../components/ui/Icon'

interface ReplayControlsProps {
  second: number
  durationSeconds: number
  playing: boolean
  speed: number
  onTogglePlay: () => void
  onSeek: (second: number) => void
  onSpeedChange: (speed: number) => void
}

/** Play/pause, per-second scrubber and speed buttons of the round replay. */
export const ReplayControls = memo(function ReplayControls({
  second,
  durationSeconds,
  playing,
  speed,
  onTogglePlay,
  onSeek,
  onSpeedChange,
}: ReplayControlsProps) {
  return (
    <div className="flex flex-wrap items-center gap-3 text-sm">
      <button
        type="button"
        onClick={onTogglePlay}
        title="Spacja"
        className="min-h-11 w-28 rounded-lg whitespace-nowrap bg-primary-500 px-3 py-1.5 font-medium text-primary-950 transition hover:bg-primary-400"
      >
        <Icon name={playing ? 'pause' : 'play'} className="inline h-4 w-4 align-text-bottom" />{' '}
        {playing ? 'Pauza' : 'Odtwórz'}
      </button>
      <input
        type="range"
        min={0}
        max={durationSeconds}
        step={1}
        value={second}
        onChange={(event) => onSeek(Number(event.target.value))}
        aria-label="Sekunda rundy"
        className="h-11 min-w-40 flex-1 accent-primary-500 lg:h-auto"
      />
      <span className="w-24 text-center font-mono text-text-muted">
        {formatRoundTime(second)} / {formatRoundTime(durationSeconds)}
      </span>
      <div className="flex overflow-hidden rounded-lg border border-control-border">
        {REPLAY_SETTINGS.speeds.map((option) => (
          <button
            key={option}
            type="button"
            onClick={() => onSpeedChange(option)}
            className={`min-h-11 px-2 py-1 max-lg:min-w-11 lg:min-h-9 ${speed === option ? 'bg-text text-surface-page' : 'text-text-muted hover:text-white'}`}
          >
            {option}x
          </button>
        ))}
      </div>
    </div>
  )
})
