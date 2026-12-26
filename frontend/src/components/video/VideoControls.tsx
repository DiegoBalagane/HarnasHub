import { memo } from 'react'
import { IconButton } from '../ui/IconButton'
import { formatVideoTime, VIDEO_FPS } from './frames'

const speeds = [0.25, 0.5, 0.75, 1]

const textButton =
  'min-h-11 min-w-11 rounded-lg px-2 text-sm whitespace-nowrap transition-colors hover:bg-surface-raised'

interface VideoControlsProps {
  isPlaying: boolean
  time: number
  duration: number
  speed: number
  loop: boolean
  onToggle: () => void
  onStep: (frames: number) => void
  onSeek: (seconds: number) => void
  onSpeed: (speed: number) => void
  onToggleLoop: () => void
  onFullscreen: () => void
  /** The player fills the page itself, so the button closes it. */
  isExpanded: boolean
  isMarkerShown: boolean
  /** Absent when the film has no crosshair marker to switch. */
  onToggleMarker?: () => void
}

/** Seek bar, play, frame steps, speed, loop, crosshair marker and full screen. */
export const VideoControls = memo(function VideoControls({
  isPlaying,
  time,
  duration,
  speed,
  loop,
  onToggle,
  onStep,
  onSeek,
  onSpeed,
  onToggleLoop,
  onFullscreen,
  isExpanded,
  isMarkerShown,
  onToggleMarker,
}: VideoControlsProps) {
  return (
    <div className="flex flex-col gap-1 bg-surface-card px-2 pb-2 text-text">
      <input
        type="range"
        aria-label="Pozycja w filmie"
        aria-valuetext={`${formatVideoTime(time)} z ${formatVideoTime(duration)}`}
        min={0}
        max={duration || 0}
        step={1 / VIDEO_FPS}
        value={Math.min(time, duration || 0)}
        onChange={(event) => onSeek(Number(event.target.value))}
        className="h-11 w-full cursor-pointer accent-primary-400"
      />

      <div className="flex flex-wrap items-center gap-1">
        <IconButton
          icon={isPlaying ? 'pause' : 'play'}
          label={isPlaying ? 'Pauza' : 'Odtwórz'}
          onClick={onToggle}
        />
        <IconButton icon="chevronLeft" label="Klatka wstecz" onClick={() => onStep(-1)} />
        <IconButton icon="chevronRight" label="Klatka naprzód" onClick={() => onStep(1)} />
        <span className="px-1 text-sm text-text-muted tabular-nums">
          {formatVideoTime(time)} / {formatVideoTime(duration)}
        </span>

        <div role="group" aria-label="Prędkość" className="ml-auto flex">
          {speeds.map((option) => (
            <button
              key={option}
              type="button"
              aria-pressed={speed === option}
              onClick={() => onSpeed(option)}
              className={`${textButton} ${speed === option ? 'bg-surface-raised font-medium' : 'text-text-muted'}`}
            >
              {option}x
            </button>
          ))}
        </div>
        <button
          type="button"
          aria-pressed={loop}
          onClick={onToggleLoop}
          className={`${textButton} ${loop ? 'bg-surface-raised font-medium' : 'text-text-muted'}`}
        >
          Pętla
        </button>
        {onToggleMarker && (
          <button
            type="button"
            aria-pressed={isMarkerShown}
            onClick={onToggleMarker}
            className={`${textButton} ${isMarkerShown ? 'bg-surface-raised font-medium' : 'text-text-muted'}`}
          >
            Celownik
          </button>
        )}
        <button type="button" onClick={onFullscreen} className={`${textButton} text-text-muted`}>
          {isExpanded ? 'Zamknij pełny ekran' : 'Pełny ekran'}
        </button>
      </div>
    </div>
  )
})
