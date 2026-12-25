import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { TeamMember } from './rosterApi'

export const steamLinkApi = {
  /** Starts a one-time linking attempt and returns the Steam address to navigate to. */
  start: () => apiClient.post<{ authorizationUrl: string }>(API_ENDPOINTS.steamLink.start, {}),
  /** Finishes linking with the state and the `openid.*` fields Steam sent back. */
  complete: (state: string, parameters: Record<string, string>) =>
    apiClient.post<TeamMember>(API_ENDPOINTS.steamLink.complete, { state, parameters }),
}
