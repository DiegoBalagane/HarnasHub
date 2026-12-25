/** Returns the nickname out of a pasted FACEIT profile link, or the trimmed text when it is not one. */
export function parseFaceitNickname(input: string): string {
  const trimmed = input.trim()
  const match = /faceit\.com\/(?:[a-z]{2}(?:-[a-z]{2})?\/)?players\/([^/?#\s]+)/i.exec(trimmed)
  return match ? match[1] : trimmed
}
