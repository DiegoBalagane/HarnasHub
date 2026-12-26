// Loaded on demand: the file name keeps mediabunny in its own chunk, outside the PWA precache.
import {
  ALL_FORMATS,
  BlobSource,
  BufferTarget,
  CanvasSink,
  Conversion,
  ConversionCanceledError,
  Input,
  Mp4OutputFormat,
  Output,
  Quality,
} from 'mediabunny'
import {
  fitDimensions,
  MAX_CLIP_SECONDS,
  MAX_POSTER_BYTES,
  MAX_VIDEO_BYTES,
  VideoError,
  type ClipRange,
  type PreparedVideo,
} from './videoRules'

interface CompressOptions {
  range: ClipRange
  onProgress: (fraction: number) => void
  signal: AbortSignal
}

const aborted = () => new DOMException('Compression cancelled', 'AbortError')

async function canvasToJpeg(canvas: HTMLCanvasElement | OffscreenCanvas): Promise<Blob> {
  for (const quality of [0.8, 0.6, 0.4]) {
    const blob =
      'convertToBlob' in canvas
        ? await canvas.convertToBlob({ type: 'image/jpeg', quality })
        : await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', quality))
    if (blob && blob.size <= MAX_POSTER_BYTES) return blob
  }
  throw new VideoError('unreadable')
}

async function makePoster(video: Blob): Promise<Blob> {
  const input = new Input({ source: new BlobSource(video), formats: ALL_FORMATS })
  try {
    const track = await input.getPrimaryVideoTrack()
    if (!track) throw new VideoError('unreadable')
    const sink = new CanvasSink(track, { width: 480 })
    // A moment in, so that a fade or a loading frame does not end up as the poster.
    const frame = await sink.getCanvas(Math.min(1, (await input.computeDuration()) / 2))
    if (!frame) throw new VideoError('unreadable')
    return await canvasToJpeg(frame.canvas)
  } finally {
    input.dispose()
  }
}

/** Cuts the recording to the range and re-encodes it as a small silent H.264 MP4 with a poster. */
export async function compressVideo(
  file: File,
  { range, onProgress, signal }: CompressOptions,
): Promise<PreparedVideo> {
  if (typeof VideoEncoder === 'undefined') throw new VideoError('no-encoder')

  const input = new Input({ source: new BlobSource(file), formats: ALL_FORMATS })
  try {
    const track = await input.getPrimaryVideoTrack().catch(() => null)
    if (!track) throw new VideoError('unreadable')

    const duration = await input.computeDuration()
    const start = Math.min(range.start, Math.max(0, duration - 1))
    const end = Math.min(range.end, duration, start + MAX_CLIP_SECONDS)
    const size = fitDimensions(await track.getDisplayWidth(), await track.getDisplayHeight())

    const target = new BufferTarget()
    const output = new Output({ format: new Mp4OutputFormat({ fastStart: 'in-memory' }), target })
    const conversion = await Conversion.init({
      input,
      output,
      trim: { start, end },
      video: {
        codec: 'avc',
        ...size,
        fit: 'contain',
        frameRate: 30,
        // Enough for the lineup's surroundings to stay sharp at 1080p; the player draws the crosshair itself.
        quality: new Quality({ bitrate: 6_000_000 }),
        keyFrameInterval: 1,
        forceTranscode: true,
        allowTransformationMetadata: false,
      },
      audio: { discard: true },
      // Nothing about the recording, such as its title or date, goes along.
      tags: {},
      showWarnings: false,
    })

    // With the sound left out on purpose the picture is all there is: without it the conversion is invalid.
    if (!conversion.isValid) {
      const dropped = conversion.discardedTracks.find((entry) => entry.track.type === 'video')
      throw new VideoError(dropped?.reason === 'no_encodable_target_codec' ? 'no-encoder' : 'unreadable')
    }

    const cancel = () => void conversion.cancel()
    signal.addEventListener('abort', cancel)
    try {
      if (signal.aborted) throw aborted()
      conversion.onProgress = onProgress
      await conversion.execute()
    } catch (error) {
      if (signal.aborted || error instanceof ConversionCanceledError) throw aborted()
      throw new VideoError('unreadable')
    } finally {
      signal.removeEventListener('abort', cancel)
    }

    if (!target.buffer) throw new VideoError('unreadable')
    const video = new Blob([target.buffer], { type: 'video/mp4' })
    if (video.size > MAX_VIDEO_BYTES) throw new VideoError('result-too-big')

    return { video, poster: await makePoster(video), sourceBytes: file.size }
  } finally {
    input.dispose()
  }
}
