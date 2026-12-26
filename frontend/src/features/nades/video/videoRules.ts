/** Longest film of a grenade. */
export const MAX_CLIP_SECONDS = 30
/** Largest recording the browser is asked to compress. */
export const MAX_SOURCE_BYTES = 2 * 1024 ** 3
/** Largest film and poster the server accepts, mirrors UploadLimits. */
export const MAX_VIDEO_BYTES = 32 * 1024 ** 2
export const MAX_POSTER_BYTES = 200 * 1024

/** Part of the recording to keep, in seconds. */
export interface ClipRange {
  start: number
  end: number
}

/** A film ready to be sent, with the size of what it was made from. */
export interface PreparedVideo {
  video: Blob
  poster: Blob
  sourceBytes: number
}

/** Why a recording could not be turned into a film. */
export type VideoErrorCode = 'no-encoder' | 'unreadable' | 'too-big' | 'result-too-big' | 'load-failed'

const messages: Record<VideoErrorCode, string> = {
  'no-encoder':
    'Ta przeglądarka nie potrafi skompresować filmu. Użyj Chrome, Edge albo Firefoksa na komputerze lub Safari 16.4+, albo wklej link do YouTube.',
  unreadable: 'Nie da się odczytać tego nagrania. Zapisz je jako MP4 (H.264) i spróbuj ponownie.',
  'too-big': 'Plik ma ponad 2 GB. Przytnij nagranie w innym programie albo nagraj krótsze.',
  'result-too-big': 'Film po kompresji jest za duży. Skróć wybrany fragment.',
  'load-failed': 'Nie udało się załadować kompresora. Sprawdź internet i odśwież stronę.',
}

/** A compression failure with a message for the player. */
export class VideoError extends Error {
  readonly code: VideoErrorCode

  constructor(code: VideoErrorCode) {
    super(messages[code])
    this.code = code
  }
}

/** The range after a new recording: its beginning, at most the longest allowed. */
export function initialRange(duration?: number): ClipRange {
  return { start: 0, end: duration ? Math.min(duration, MAX_CLIP_SECONDS) : MAX_CLIP_SECONDS }
}

/** Moves one end of the range; the other follows so that the clip stays non-empty and short enough. */
export function moveRange(
  range: ClipRange,
  edge: keyof ClipRange,
  value: number,
  duration = Number.POSITIVE_INFINITY,
): ClipRange {
  const minimum = 1
  if (!Number.isFinite(value)) return range

  if (edge === 'start') {
    const start = Math.max(0, Math.min(value, duration - minimum))
    let { end } = range
    if (end < start + minimum) end = start + MAX_CLIP_SECONDS
    return { start, end: Math.min(end, start + MAX_CLIP_SECONDS, duration) }
  }

  const end = Math.min(duration, Math.max(value, minimum))
  let { start } = range
  if (start > end - minimum) start = end - MAX_CLIP_SECONDS
  return { start: Math.max(0, start, end - MAX_CLIP_SECONDS), end }
}

/** Size of the film: inside 1920x1080 (1080x1920 for portrait), both sides even, never enlarged. */
export function fitDimensions(width: number, height: number): { width: number; height: number } {
  const [maxWidth, maxHeight] = width >= height ? [1920, 1080] : [1080, 1920]
  const scale = Math.min(1, maxWidth / width, maxHeight / height)
  const even = (side: number) => Math.max(2, Math.round((side * scale) / 2) * 2)
  return { width: even(width), height: even(height) }
}

/** A file size in MB or, from 1 GB, in GB. */
export function formatSize(bytes: number): string {
  const isLarge = bytes >= 1024 ** 3
  const value = bytes / 1024 ** (isLarge ? 3 : 2)
  const digits = value < 100 ? 1 : 0
  return `${value.toLocaleString('pl-PL', { maximumFractionDigits: digits })} ${isLarge ? 'GB' : 'MB'}`
}
