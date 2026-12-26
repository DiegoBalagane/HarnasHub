import { MAX_POSTER_BYTES, VideoError } from './videoRules'

/** The canvas as a JPEG the server accepts. */
export async function canvasToJpeg(canvas: HTMLCanvasElement | OffscreenCanvas): Promise<Blob> {
  for (const quality of [0.8, 0.6, 0.4]) {
    const blob =
      'convertToBlob' in canvas
        ? await canvas.convertToBlob({ type: 'image/jpeg', quality })
        : await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', quality))
    if (blob && blob.size <= MAX_POSTER_BYTES) return blob
  }
  throw new VideoError('unreadable')
}

/** Poster taken with a `<video>` element, for browsers that cannot decode frames themselves. */
export async function makeElementPoster(film: Blob): Promise<Blob> {
  const video = document.createElement('video')
  const url = URL.createObjectURL(film)
  const next = (event: 'loadeddata' | 'seeked') =>
    new Promise<void>((resolve, reject) => {
      video.addEventListener(event, () => resolve(), { once: true })
      video.addEventListener('error', () => reject(new VideoError('unreadable')), { once: true })
    })
  try {
    video.muted = true
    video.playsInline = true
    video.preload = 'auto'
    const loaded = next('loadeddata')
    video.src = url
    await loaded

    // A moment in, so that a fade or a loading frame does not end up as the poster.
    const sought = next('seeked')
    video.currentTime = Math.min(1, video.duration / 2)
    await sought

    const canvas = document.createElement('canvas')
    canvas.width = 480
    canvas.height = Math.round((480 * video.videoHeight) / video.videoWidth)
    canvas.getContext('2d')?.drawImage(video, 0, 0, canvas.width, canvas.height)
    return await canvasToJpeg(canvas)
  } finally {
    video.removeAttribute('src')
    URL.revokeObjectURL(url)
  }
}
