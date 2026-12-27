/** Longest nickname written above a dot; longer ones would cover the map and each other. */
const MAX_LABEL_CHARS = 10

/** A nickname cut to fit above a replay dot (by whole characters, so emoji stay intact). */
export function playerLabel(name: string, maxChars = MAX_LABEL_CHARS): string {
  const chars = Array.from(name)
  return chars.length > maxChars ? `${chars.slice(0, maxChars - 1).join('')}…` : name
}
