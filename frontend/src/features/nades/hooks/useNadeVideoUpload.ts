import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'
import { ApiError } from '../../../services/apiClient'
import { nadesApi } from '../../../services/nadesApi'
import { holdUnload } from '../../../services/unloadGuard'
import { NO_RESPONSE_MESSAGE, STALLED_UPLOAD_MESSAGE } from '../../../services/uploadWatchdog'
import {
  initialRange,
  MAX_SOURCE_BYTES,
  VideoError,
  type ClipRange,
  type PreparedVideo,
} from '../video/videoRules'

/** What the film is going through right now. */
export type VideoStage = 'idle' | 'compressing' | 'uploading'

function messageOf(error: unknown): string {
  if (error instanceof VideoError || error instanceof ApiError) return error.message
  const known = [STALLED_UPLOAD_MESSAGE, NO_RESPONSE_MESSAGE]
  if (error instanceof Error && known.includes(error.message)) return error.message
  return 'Nie udało się przygotować filmu. Spróbuj ponownie.'
}

/** A chosen recording and its way to the server: cut, compressed in the browser, then sent. */
export function useNadeVideoUpload() {
  const [file, setFileState] = useState<File | null>(null)
  const [range, setRangeState] = useState<ClipRange>(() => initialRange())
  const [prepared, setPrepared] = useState<PreparedVideo | null>(null)
  const [stage, setStage] = useState<VideoStage>('idle')
  const [progress, setProgress] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const controller = useRef<AbortController | null>(null)
  const isGone = useRef(false)
  const queryClient = useQueryClient()

  // Closing the form stops whatever is running, and nothing new starts after that.
  useEffect(() => {
    isGone.current = false
    return () => {
      isGone.current = true
      controller.current?.abort()
    }
  }, [])

  const setFile = useCallback((next: File | null) => {
    const isTooBig = next !== null && next.size > MAX_SOURCE_BYTES
    setFileState(isTooBig ? null : next)
    setRangeState(initialRange())
    setPrepared(null)
    setError(isTooBig ? new VideoError('too-big').message : null)
  }, [])

  // Another fragment makes the film compressed so far useless.
  const setRange = useCallback((next: ClipRange) => {
    setRangeState(next)
    setPrepared(null)
  }, [])

  const cancel = useCallback(() => controller.current?.abort(), [])

  async function run<T>(next: VideoStage, task: (signal: AbortSignal) => Promise<T>): Promise<T | null> {
    if (isGone.current) return null
    const abort = new AbortController()
    controller.current = abort
    const release = holdUnload()
    setStage(next)
    setProgress(0)
    setError(null)
    try {
      return await task(abort.signal)
    } catch (failure) {
      if (!abort.signal.aborted) setError(messageOf(failure))
      return null
    } finally {
      release()
      setStage('idle')
    }
  }

  /** Compresses the chosen fragment, or returns the film already made from it. */
  async function prepare(): Promise<PreparedVideo | null> {
    if (prepared || !file) return prepared
    return run('compressing', async (signal) => {
      const { compressVideo } = await import('../video/video-compressor').catch(() => {
        throw new VideoError('load-failed')
      })
      const film = await compressVideo(file, { range, signal, onProgress: setProgress })
      setPrepared(film)
      return film
    })
  }

  /** Sends a prepared film; false when it did not get there. */
  async function upload(nadeId: string, film: PreparedVideo): Promise<boolean> {
    const sent = await run('uploading', async (signal) => {
      const form = new FormData()
      form.append('video', film.video, 'video.mp4')
      form.append('poster', film.poster, 'poster.jpg')
      await nadesApi.uploadVideo(nadeId, form, setProgress, signal)
      void queryClient.invalidateQueries({ queryKey: ['nades'] })
      return true
    })
    return sent === true
  }

  return { file, setFile, range, setRange, prepared, stage, progress, error, cancel, prepare, upload }
}

/** Everything the film picker needs from the upload. */
export type NadeVideoUpload = ReturnType<typeof useNadeVideoUpload>
