/** A stretch of a recording in milliseconds. */
export type Span = [startMs: number, endMs: number]

/** How far the tracks may run apart before they are pulled back together, in seconds. */
export const MAX_DRIFT_SECONDS = 0.08

/** Turns the flat [start, end, start, end…] list of the API into spans. */
export function toSpans(pairs: readonly number[]): Span[] {
  const spans: Span[] = []
  for (let i = 0; i + 1 < pairs.length; i += 2) spans.push([pairs[i], pairs[i + 1]])
  return spans
}

/** The union of everybody's speech, in order. */
export function mergeSpans(spans: readonly Span[]): Span[] {
  const sorted = [...spans].sort((a, b) => a[0] - b[0])
  const merged: Span[] = []
  for (const [start, end] of sorted) {
    const last = merged[merged.length - 1]
    if (last && start <= last[1]) last[1] = Math.max(last[1], end)
    else merged.push([start, end])
  }
  return merged
}

/** Where the next utterance after `positionMs` begins, or null when nobody speaks any more. */
export function nextSpeechStart(merged: readonly Span[], positionMs: number): number | null {
  // The margin keeps a second press from landing on the utterance it has just jumped to.
  const next = merged.find(([start]) => start > positionMs + 250)
  return next ? next[0] : null
}

/** "1:02:07" or "4:05". */
export function formatPosition(seconds: number): string {
  const total = Math.max(0, Math.floor(seconds))
  const hours = Math.floor(total / 3600)
  const minutes = Math.floor((total % 3600) / 60)
  const rest = String(total % 60).padStart(2, '0')
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, '0')}:${rest}` : `${minutes}:${rest}`
}

/** Whether a person is heard: any solo silences everybody else, otherwise only muting does. */
export function isAudible(id: string, muted: ReadonlySet<string>, solo: ReadonlySet<string>): boolean {
  return solo.size > 0 ? solo.has(id) : !muted.has(id)
}

/** An SVG path of blocks on a 1-unit high lane whose width is the recording's length in milliseconds. */
export function lanePath(spans: readonly Span[]): string {
  return spans.map(([start, end]) => `M${start} 0H${end}V1H${start}Z`).join('')
}
