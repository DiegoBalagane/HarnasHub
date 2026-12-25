/** Lowest and highest SteamID64 of an individual account (the backend's SteamId64Format). */
const minSteamId64 = BigInt('76561197960265728')
const maxSteamId64 = BigInt('76561202255233023')

/** True for an empty value (clears the ID) or 17 digits within the individual-account range. */
export function isValidSteamId64(value: string): boolean {
  const trimmed = value.trim()
  if (trimmed === '') return true
  if (!/^\d{17}$/.test(trimmed)) return false
  const id = BigInt(trimmed)
  return id >= minSteamId64 && id <= maxSteamId64
}

/** What a Manager typed or pasted: the SteamID64 it stands for, or a custom-URL link that carries no number. */
export function readSteamIdInput(input: string): { value: string; isVanityLink: boolean } {
  const profile = /steamcommunity\.com\/profiles\/(\d{17})(?!\d)/i.exec(input)
  if (profile) return { value: profile[1], isVanityLink: false }
  return { value: input, isVanityLink: /steamcommunity\.com\/id\//i.test(input) }
}
