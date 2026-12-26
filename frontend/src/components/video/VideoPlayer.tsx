import { useCallback, useRef, useState } from 'react'
import { CrosshairMarker } from './CrosshairMarker'
import { handleVideoKey } from './videoKeys'
import { useVideoPlayback } from './useVideoPlayback'
import { VideoControls } from './VideoControls'

interface VideoPlayerProps {
  src: string
  title: string
  poster?: string
  /** The address stopped working, e.g. a signed link expired. */
  onSourceError?: () => void
  /** For game recordings, where the aim is the middle of the picture: a marker that can be switched off. */
  hasCrosshair?: boolean
  className?: string
}

/** Small player for short muted clips: seeking, frame steps, slow motion, loop and full screen. */
export function VideoPlayer({
  src,
  title,
  poster,
  onSourceError,
  hasCrosshair = false,
  className = '',
}: VideoPlayerProps) {
  const containerRef = useRef<HTMLDivElement>(null)
  const [isMarkerShown, setIsMarkerShown] = useState(true)
  const toggleMarker = useCallback(() => setIsMarkerShown((current) => !current), [])
  const playback = useVideoPlayback(src)
  const { videoRef, events, toggle, jump, step, toggleLoop, loop } = playback

  const toggleFullscreen = useCallback(() => {
    const container = containerRef.current
    if (document.fullscreenElement) void document.exitFullscreen()
    else if (container?.requestFullscreen) void container.requestFullscreen()
    // iPhone has no element full screen, only the video's own with system controls.
    else
      (
        videoRef.current as (HTMLVideoElement & { webkitEnterFullscreen?: () => void }) | null
      )?.webkitEnterFullscreen?.()
  }, [videoRef])

  return (
    <div
      ref={containerRef}
      role="group"
      aria-label={`Odtwarzacz: ${title}`}
      tabIndex={0}
      onKeyDown={(event) => handleVideoKey(event, { toggle, jump, step, toggleLoop, toggleFullscreen })}
      className={`flex w-full flex-col overflow-hidden rounded-md bg-black [&:fullscreen]:justify-center ${className}`}
    >
      <div className="relative flex min-w-0 [div:fullscreen>&]:min-h-0 [div:fullscreen>&]:flex-1">
        <video
          ref={videoRef}
          src={src}
          poster={poster}
          muted
          autoPlay
          playsInline
          loop={loop}
          preload="metadata"
          onClick={toggle}
          onError={onSourceError}
          {...events}
          className="aspect-video w-full min-w-0 bg-black object-contain [div:fullscreen_&]:aspect-auto [div:fullscreen_&]:h-full"
        />
        {/* The picture is centred in the element, so its middle is the element's middle whatever its shape. */}
        {hasCrosshair && isMarkerShown && <CrosshairMarker />}
      </div>
      <VideoControls
        isPlaying={playback.isPlaying}
        time={playback.time}
        duration={playback.duration}
        speed={playback.speed}
        loop={loop}
        onToggle={toggle}
        onStep={step}
        onSeek={playback.seek}
        onSpeed={playback.setSpeed}
        onToggleLoop={toggleLoop}
        onFullscreen={toggleFullscreen}
        isMarkerShown={isMarkerShown}
        onToggleMarker={hasCrosshair ? toggleMarker : undefined}
      />
    </div>
  )
}
