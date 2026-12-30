import { API_ENDPOINTS, API_SETTINGS } from '../constants'
import type { MapSide } from './mapStrategyApi'
import { apiClient } from './apiClient'

export type GrenadeType = 'Smoke' | 'Flash' | 'Molotov' | 'Frag'

/** Maps of the current competitive pool, mirrors the backend MapName enum. */
export type MapName = 'Dust2' | 'Mirage' | 'Inferno' | 'Nuke' | 'Ancient' | 'Anubis' | 'Cache'

export interface NadeEntry {
  id: string
  mapName: MapName
  type: GrenadeType
  title: string
  description: string | null
  youtubeUrl: string | null
  /** Radar-relative fraction in [0,1], measured from the left edge; null until a pin is placed on the map. */
  landingX: number | null
  /** Radar-relative fraction in [0,1], measured from the top edge; null until a pin is placed on the map. */
  landingY: number | null
  createdByUserId: string
  /** Side the lineup is thrown from; null for older entries. */
  side: MapSide | null
  /** Identifies the own video; null when there is none. */
  videoId: string | null
  videoDurationMs: number | null
  /** Radar-relative throw spot; null when not marked. */
  throwX?: number | null
  throwY?: number | null
}

export interface AddNadePayload {
  mapName: MapName
  type: GrenadeType
  /** Left out, the server names the entry from its type and map zones. */
  title?: string
  description?: string
  youtubeUrl?: string
  side?: MapSide
  /** Radar fractions of the landing and throw spots; all four or none. */
  landingX?: number
  landingY?: number
  throwX?: number
  throwY?: number
}

/** Every editable field of an entry; the map stays fixed. */
export interface UpdateNadePayload {
  nadeId: string
  type: GrenadeType
  title: string
  side: MapSide | null
  description: string | null
  youtubeUrl: string | null
}

export interface UpdateNadePositionPayload {
  nadeId: string
  /** Landing spot; both null clears the pin and the throw spot. */
  x: number | null
  y: number | null
  /** Throw spot; left out, the stored one stays. */
  throwX?: number
  throwY?: number
}

/** A temporary address the film can be streamed from. */
export interface NadeVideoLink {
  url: string
  expiresAtUtc: string
}

export const nadesApi = {
  uploadVideo: (
    nadeId: string,
    form: FormData,
    onProgress: (fraction: number) => void,
    signal: AbortSignal,
  ) => apiClient.postForm<unknown>(API_ENDPOINTS.nadeVideo(nadeId), form, onProgress, signal),
  deleteVideo: (nadeId: string) => apiClient.delete<void>(API_ENDPOINTS.nadeVideo(nadeId)),
  getVideoLink: (nadeId: string) => apiClient.get<NadeVideoLink>(API_ENDPOINTS.nadeVideo(nadeId)),
  posterUrl: (nadeId: string, videoId: string) =>
    `${API_SETTINGS.baseUrl}${API_ENDPOINTS.nadeVideo(nadeId)}/poster?v=${videoId}`,
  getNades: (filters: { mapName?: MapName; type?: GrenadeType }) => {
    const params = new URLSearchParams()
    if (filters.mapName) params.set('mapName', filters.mapName)
    if (filters.type) params.set('type', filters.type)
    const query = params.toString()
    return apiClient.get<NadeEntry[]>(`${API_ENDPOINTS.nades}${query ? `?${query}` : ''}`)
  },
  addNade: (payload: AddNadePayload) => apiClient.post<NadeEntry>(API_ENDPOINTS.nades, payload),
  updateNade: ({ nadeId, ...body }: UpdateNadePayload) =>
    apiClient.patch<NadeEntry>(API_ENDPOINTS.nadeById(nadeId), body),
  deleteNade: (nadeId: string) => apiClient.delete<void>(API_ENDPOINTS.nadeById(nadeId)),
  updateNadePosition: ({ nadeId, ...body }: UpdateNadePositionPayload) =>
    apiClient.patch<NadeEntry>(API_ENDPOINTS.nadePosition(nadeId), body),
}
