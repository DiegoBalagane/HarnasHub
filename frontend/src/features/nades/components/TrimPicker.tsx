import { useEffect, useRef, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Input } from '../../../components/ui/Input'
import { formatVideoTime } from '../../../components/video/frames'
import { initialRange, MAX_CLIP_SECONDS, moveRange, type ClipRange } from '../video/videoRules'

interface TrimPickerProps {
  file: File
  range: ClipRange
  onChange: (range: ClipRange) => void
  disabled: boolean
}

const edges = [
  { edge: 'start', label: 'Początek', here: 'Ustaw początek tutaj' },
  { edge: 'end', label: 'Koniec', here: 'Ustaw koniec tutaj' },
] as const

/** Preview of the recording with the choice of the fragment to keep; plain numbers if it cannot be played. */
export function TrimPicker({ file, range, onChange, disabled }: TrimPickerProps) {
  const videoRef = useRef<HTMLVideoElement>(null)
  // Unknown until the browser has read the recording; stays so for formats it cannot play.
  const [duration, setDuration] = useState<number>()

  useEffect(() => {
    const video = videoRef.current
    if (!video) return
    const url = URL.createObjectURL(file)
    video.src = url
    return () => URL.revokeObjectURL(url)
  }, [file])

  function handleMetadata() {
    const length = videoRef.current?.duration
    if (!length || !Number.isFinite(length)) return
    setDuration(length)
    onChange(initialRange(length))
  }

  function move(edge: keyof ClipRange, value: number) {
    onChange(moveRange(range, edge, value, duration))
  }

  // Dragging an end shows the frame it lands on.
  function drag(edge: keyof ClipRange, value: number) {
    move(edge, value)
    if (videoRef.current) videoRef.current.currentTime = value
  }

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <video
        ref={videoRef}
        controls
        muted
        playsInline
        preload="metadata"
        onLoadedMetadata={handleMetadata}
        aria-label="Podgląd nagrania"
        className={`aspect-video max-h-[40dvh] w-full rounded-md bg-black ${duration ? '' : 'hidden'}`}
      />
      {!duration && (
        <p className="text-sm text-text-muted">
          Brak podglądu tego nagrania. Podaj początek i koniec fragmentu w sekundach.
        </p>
      )}

      {edges.map(({ edge, label, here }) => (
        <div key={edge} className="flex flex-wrap items-center gap-2">
          <div className="flex min-w-0 flex-1 basis-48 items-center gap-2 text-sm">
            <span className="w-16 shrink-0">{label}</span>
            {duration ? (
              <input
                type="range"
                aria-label={label}
                aria-valuetext={formatVideoTime(range[edge])}
                min={0}
                max={duration}
                step={0.1}
                value={range[edge]}
                disabled={disabled}
                onChange={(event) => drag(edge, Number(event.target.value))}
                className="h-11 min-w-0 flex-1 cursor-pointer accent-primary-400"
              />
            ) : (
              <Input
                type="number"
                aria-label={`${label} (s)`}
                min={0}
                step={1}
                value={Math.round(range[edge])}
                disabled={disabled}
                onChange={(event) => move(edge, event.target.valueAsNumber)}
                className="min-w-0 flex-1"
              />
            )}
          </div>
          {duration && (
            <Button
              variant="secondary"
              size="sm"
              disabled={disabled}
              onClick={() => move(edge, videoRef.current?.currentTime ?? 0)}
            >
              {here}
            </Button>
          )}
        </div>
      ))}

      <p className="text-sm text-text-muted tabular-nums">
        Fragment: {formatVideoTime(range.start)} – {formatVideoTime(range.end)} (
        {Math.round(range.end - range.start)} s, najwyżej {MAX_CLIP_SECONDS} s)
      </p>
    </div>
  )
}
