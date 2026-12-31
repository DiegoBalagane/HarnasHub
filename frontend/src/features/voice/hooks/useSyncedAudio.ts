import { useCallback, useEffect, useRef, useState } from 'react'
import type { VoiceTrack } from '../../../services/voiceApi'
import { isAudible, MAX_DRIFT_SECONDS } from '../timeline'

const POSITION_INTERVAL_MS = 250
const DRIFT_INTERVAL_MS = 1000
/** A short wait of one track is normal after a seek; a longer one stops the others. */
const STALL_GRACE_MS = 300
/** An address is asked for again at most this often, so a missing file cannot loop. */
const REFRESH_PAUSE_MS = 30_000
const HAVE_FUTURE_DATA = 3

/** Plays one `<audio>` per person as if they were one recording. The longest track is the clock; the others follow it.
 * Nothing is decoded in the page: hours of several voices would not fit in memory. */
export function useSyncedAudio(tracks: VoiceTrack[], refreshUrls: () => Promise<VoiceTrack[]>) {
  const elements = useRef(new Map<string, HTMLAudioElement>())
  const stalled = useRef(new Set<string>())
  const stallTimers = useRef(new Map<string, ReturnType<typeof setTimeout>>())
  /** Whether the listener wants sound, which stays true while everything waits for one slow track. */
  const wantsPlay = useRef(false)
  const positionRef = useRef(0)
  const lastRefresh = useRef(0)
  const isRefreshing = useRef(false)

  const [urls, setUrls] = useState<Record<string, string>>({})
  const [position, setPosition] = useState(0)
  const [isPlaying, setIsPlaying] = useState(false)
  const [isBuffering, setIsBuffering] = useState(false)
  const [rate, setRateState] = useState(1)
  const [muted, setMuted] = useState<ReadonlySet<string>>(new Set())
  const [solo, setSolo] = useState<ReadonlySet<string>>(new Set())
  const [broken, setBroken] = useState<ReadonlySet<string>>(new Set())

  // The first address of each track is kept: a refetch signs a new one, which would restart the sound.
  const missing = tracks.filter((track) => track.url && !urls[track.id])
  if (missing.length > 0) {
    setUrls({ ...urls, ...Object.fromEntries(missing.map((track) => [track.id, track.url!])) })
  }

  const playable = tracks.filter((track) => urls[track.id] && !broken.has(track.id))
  const clockId = playable.reduce<VoiceTrack | null>(
    (best, track) => (best && best.durationMs >= track.durationMs ? best : track),
    null,
  )?.id
  const duration = Math.max(0, ...tracks.map((track) => track.durationMs)) / 1000

  const clock = useCallback(() => (clockId ? elements.current.get(clockId) : undefined), [clockId])

  const startElement = useCallback((element: HTMLAudioElement) => {
    // A rejected play (blocked, or interrupted by a pause) shows up as a paused player, which the listener can restart.
    void element.play()?.catch(() => undefined)
  }, [])

  /** Puts every track that has sound at `seconds` in the same place, playing when wanted. */
  const startAll = useCallback(
    (seconds: number) => {
      elements.current.forEach((element) => {
        if (Number.isFinite(element.duration) && seconds >= element.duration) return
        if (Math.abs(element.currentTime - seconds) > MAX_DRIFT_SECONDS) element.currentTime = seconds
        startElement(element)
      })
    },
    [startElement],
  )

  const pauseAll = useCallback(() => elements.current.forEach((element) => element.pause()), [])

  const play = useCallback(() => {
    wantsPlay.current = true
    setIsPlaying(true)
    if (positionRef.current >= duration - 0.1) positionRef.current = 0
    setPosition(positionRef.current)
    startAll(positionRef.current)
  }, [duration, startAll])

  const pause = useCallback(() => {
    wantsPlay.current = false
    setIsPlaying(false)
    setIsBuffering(false)
    stalled.current.clear()
    pauseAll()
  }, [pauseAll])

  const seek = useCallback(
    (seconds: number) => {
      const target = Math.min(Math.max(0, seconds), duration)
      positionRef.current = target
      setPosition(target)
      elements.current.forEach((element) => {
        element.currentTime = Number.isFinite(element.duration) ? Math.min(target, element.duration) : target
      })
      if (wantsPlay.current) startAll(target)
    },
    [duration, startAll],
  )

  const resumeIfReady = useCallback(
    (id: string) => {
      clearTimeout(stallTimers.current.get(id))
      if (!stalled.current.delete(id) || stalled.current.size > 0) return
      setIsBuffering(false)
      if (wantsPlay.current) startAll(positionRef.current)
    },
    [startAll],
  )

  const onWaiting = useCallback((id: string) => {
    clearTimeout(stallTimers.current.get(id))
    stallTimers.current.set(
      id,
      setTimeout(() => {
        const element = elements.current.get(id)
        if (!wantsPlay.current || !element || element.readyState >= HAVE_FUTURE_DATA) return
        stalled.current.add(id)
        setIsBuffering(true)
        // The waiting track is left playing, so that the browser keeps loading it and says when it can go on.
        elements.current.forEach((other, otherId) => {
          if (!stalled.current.has(otherId)) other.pause()
        })
      }, STALL_GRACE_MS),
    )
  }, [])

  /** The address of a file stops working after two hours: ask for new ones and go on from the same second. */
  const onError = useCallback(
    async (id: string) => {
      // Addresses expire together, so the other tracks fail while the new ones are on their way.
      if (isRefreshing.current) return
      if (Date.now() - lastRefresh.current < REFRESH_PAUSE_MS) {
        setBroken((current) => new Set(current).add(id))
        resumeIfReady(id)
        return
      }

      lastRefresh.current = Date.now()
      isRefreshing.current = true
      try {
        const fresh = await refreshUrls()
        setUrls(Object.fromEntries(fresh.flatMap((track) => (track.url ? [[track.id, track.url]] : []))))
        setBroken(new Set())
      } catch {
        setBroken((current) => new Set(current).add(id))
      } finally {
        isRefreshing.current = false
      }
    },
    [refreshUrls, resumeIfReady],
  )

  const onLoadedMetadata = useCallback(
    (id: string) => {
      const element = elements.current.get(id)
      if (!element) return
      element.playbackRate = rate
      if (positionRef.current > 0 && positionRef.current < element.duration) {
        element.currentTime = positionRef.current
      }
      if (wantsPlay.current && stalled.current.size === 0) startElement(element)
    },
    [rate, startElement],
  )

  const onEnded = useCallback(
    (id: string) => {
      if (id !== clockId) return
      positionRef.current = duration
      setPosition(duration)
      pause()
    },
    [clockId, duration, pause],
  )

  const register = useCallback((id: string, element: HTMLAudioElement | null) => {
    if (element) elements.current.set(id, element)
    else elements.current.delete(id)
  }, [])

  const setRate = useCallback((next: number) => {
    setRateState(next)
    elements.current.forEach((element) => {
      element.playbackRate = next
    })
  }, [])

  const toggle = useCallback((set: ReadonlySet<string>, id: string) => {
    const next = new Set(set)
    if (!next.delete(id)) next.add(id)
    return next
  }, [])
  const toggleMute = useCallback((id: string) => setMuted((set) => toggle(set, id)), [toggle])
  const toggleSolo = useCallback((id: string) => setSolo((set) => toggle(set, id)), [toggle])

  // `muted`, not `volume`: iOS ignores the volume of a media element.
  useEffect(() => {
    // A solo of a voice removed meanwhile must not silence the rest.
    const soloed = new Set([...solo].filter((id) => elements.current.has(id)))
    elements.current.forEach((element, id) => {
      element.muted = !isAudible(id, muted, soloed)
    })
  }, [muted, solo, urls, tracks])

  useEffect(() => {
    if (!isPlaying || isBuffering) return

    const followPosition = setInterval(() => {
      const element = clock()
      if (!element || element.paused) return
      positionRef.current = element.currentTime
      setPosition(element.currentTime)
    }, POSITION_INTERVAL_MS)

    const pullTogether = setInterval(() => {
      const main = clock()
      if (!main || main.paused) return
      elements.current.forEach((element) => {
        if (element === main) return
        if (Number.isFinite(element.duration) && main.currentTime >= element.duration) return
        if (Math.abs(element.currentTime - main.currentTime) > MAX_DRIFT_SECONDS) {
          element.currentTime = main.currentTime
        }
        if (element.paused) startElement(element)
      })
    }, DRIFT_INTERVAL_MS)

    return () => {
      clearInterval(followPosition)
      clearInterval(pullTogether)
    }
  }, [isPlaying, isBuffering, clock, startElement])

  // A track that filled its buffer without telling would otherwise hold the others for ever.
  useEffect(() => {
    if (!isBuffering) return
    const check = setInterval(() => {
      stalled.current.forEach((id) => {
        const element = elements.current.get(id)
        if (!element || element.readyState >= HAVE_FUTURE_DATA) resumeIfReady(id)
      })
    }, DRIFT_INTERVAL_MS)
    return () => clearInterval(check)
  }, [isBuffering, resumeIfReady])

  useEffect(() => {
    const timers = stallTimers.current
    return () => timers.forEach(clearTimeout)
  }, [])

  return {
    urls,
    position,
    duration,
    isPlaying,
    isBuffering,
    rate,
    muted,
    solo,
    broken,
    play,
    pause,
    seek,
    setRate,
    toggleMute,
    toggleSolo,
    register,
    onWaiting,
    onCanPlay: resumeIfReady,
    onError,
    onLoadedMetadata,
    onEnded,
  }
}
