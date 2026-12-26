import { useCallback, useRef, useState, type KeyboardEvent } from 'react'
import { CrosshairMarker } from './CrosshairMarker'
import { useExpandedView } from './useExpandedView'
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

  const { isExpanded, toggleExpanded, collapse } = useExpandedView(containerRef)

  const toggleFullscreen = useCallback(() => {
    const container = containerRef.current
    if (document.fullscreenElement) void document.exitFullscreen()
    else if (container?.requestFullscreen) void container.requestFullscreen()
    else toggleExpanded()
  }, [toggleExpanded])

  function handleKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (isExpanded && event.key === 'Escape') {
      // Kept from the dialog around the player, which would close on it.
      event.stopPropagation()
      event.preventDefault()
      collapse()
      return
    }
    handleVideoKey(event, { toggle, jump, step, toggleLoop, toggleFullscreen })
  }

  return (
    <div
      ref={containerRef}
      role="group"
      aria-label={`Odtwarzacz: ${title}`}
      tabIndex={0}
      onKeyDown={handleKeyDown}
      data-expanded={isExpanded || undefined}
      className={
        isExpanded
          ? // Also undoes the browser's own popover box. The padding keeps the controls clear of the notch and home bar.
            'fixed inset-0 z-50 m-0 flex h-dvh max-h-none w-full max-w-none flex-col justify-center overflow-hidden border-0 bg-black pt-[env(safe-area-inset-top)] pr-[env(safe-area-inset-right)] pb-[env(safe-area-inset-bottom)] pl-[env(safe-area-inset-left)]'
          : `flex w-full flex-col overflow-hidden rounded-md bg-black [&:fullscreen]:justify-center ${className}`
      }
    >
      <div
        className={`relative flex min-w-0 [div:fullscreen>&]:min-h-0 [div:fullscreen>&]:flex-1 ${isExpanded ? 'min-h-0 flex-1' : ''}`}
      >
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
          className={`w-full min-w-0 bg-black object-contain [div:fullscreen_&]:aspect-auto [div:fullscreen_&]:h-full ${isExpanded ? 'h-full min-h-0' : 'aspect-video'}`}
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
        isExpanded={isExpanded}
        isMarkerShown={isMarkerShown}
        onToggleMarker={hasCrosshair ? toggleMarker : undefined}
      />
    </div>
  )
}
