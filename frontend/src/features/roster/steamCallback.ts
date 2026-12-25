/** What Steam's return carried: a response to verify, a cancelled sign-in, or nothing usable. */
export type SteamCallback =
  | { kind: 'response'; state: string; parameters: Record<string, string> }
  | { kind: 'cancelled' }
  | { kind: 'invalid' }

/** Parses the URL fragment the backend callback redirects with. */
export function parseSteamCallback(hash: string): SteamCallback {
  const params = new URLSearchParams(hash.replace(/^#/, ''))

  if (params.get('openid.mode') === 'cancel') {
    return { kind: 'cancelled' }
  }

  const state = params.get('state')
  const parameters = Object.fromEntries([...params].filter(([key]) => key.startsWith('openid.')))

  if (params.has('error') || !state || parameters['openid.mode'] !== 'id_res') {
    return { kind: 'invalid' }
  }

  return { kind: 'response', state, parameters }
}
