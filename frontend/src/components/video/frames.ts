/** Frame rate every stored video is compressed to. */
export const VIDEO_FPS = 30

/** Time in the middle of the frame `delta` frames away from the one shown at `time`, kept inside the film. */
export function frameTime(time: number, delta: number, duration: number, fps = VIDEO_FPS) {
  // The small addition keeps a time that sits exactly on a boundary from rounding into the frame before it.
  const frame = Math.floor(time * fps + 0.001) + delta
  const last = Math.max(0, Math.round(duration * fps) - 1)
  return (Math.min(last, Math.max(0, frame)) + 0.5) / fps
}

/** Seconds as "m:ss". */
export function formatVideoTime(seconds: number) {
  const whole = Number.isFinite(seconds) ? Math.max(0, Math.floor(seconds)) : 0
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`
}
