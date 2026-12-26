import { useCallback, useEffect, useRef, useState, type SyntheticEvent } from 'react'
import { frameTime } from './frames'

// One film at a time: starting another pauses the one that was playing.
let playing: HTMLVideoElement | null = null

/** State and controls of a single `<video>`; the position survives a change of its address. */
export function useVideoPlayback(src: string) {
  const videoRef = useRef<HTMLVideoElement>(null)
  const position = useRef(0)
  const [isPlaying, setIsPlaying] = useState(false)
  const [time, setTime] = useState(0)
  const [duration, setDuration] = useState(0)
  const [speed, setSpeed] = useState(1)
  const [loop, setLoop] = useState(true)

  useEffect(() => {
    const video = videoRef.current
    if (video) video.playbackRate = speed
  }, [speed, src])

  useEffect(() => {
    const video = videoRef.current
    return () => {
      if (playing === video) playing = null
    }
  }, [])

  const seek = useCallback((to: number) => {
    const video = videoRef.current
    if (!video) return
    const end = Number.isFinite(video.duration) ? video.duration : to
    const next = Math.min(end, Math.max(0, to))
    video.currentTime = next
    position.current = next
    setTime(next)
  }, [])

  const toggle = useCallback(() => {
    const video = videoRef.current
    if (!video) return
    // A refused autoplay only leaves the film paused, with the button to start it.
    if (video.paused) void video.play()?.catch(() => undefined)
    else video.pause()
  }, [])

  const step = useCallback(
    (frames: number) => {
      const video = videoRef.current
      if (!video) return
      video.pause()
      seek(frameTime(video.currentTime, frames, video.duration || 0))
    },
    [seek],
  )

  const jump = useCallback((seconds: number) => seek((videoRef.current?.currentTime ?? 0) + seconds), [seek])

  const events = {
    onPlay: (event: SyntheticEvent<HTMLVideoElement>) => {
      if (playing && playing !== event.currentTarget) playing.pause()
      playing = event.currentTarget
      setIsPlaying(true)
    },
    onPause: () => setIsPlaying(false),
    onTimeUpdate: (event: SyntheticEvent<HTMLVideoElement>) => {
      // A failing element reports 0; the last real position is what a new address returns to.
      if (event.currentTarget.error) return
      position.current = event.currentTarget.currentTime
      setTime(position.current)
    },
    onLoadedMetadata: (event: SyntheticEvent<HTMLVideoElement>) => {
      const video = event.currentTarget
      setDuration(video.duration)
      video.playbackRate = speed
      if (position.current > 0) video.currentTime = position.current
    },
  }

  return {
    videoRef,
    events,
    isPlaying,
    time,
    duration,
    speed,
    setSpeed,
    loop,
    toggleLoop: useCallback(() => setLoop((current) => !current), []),
    toggle,
    step,
    jump,
    seek,
  }
}
