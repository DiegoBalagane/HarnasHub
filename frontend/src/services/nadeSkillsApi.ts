import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type NadeSkillLevel = 'Practising' | 'Known'

/** One member's level with one grenade. */
export interface NadeSkill {
  nadeEntryId: string
  userId: string
  name: string
  level: NadeSkillLevel
}

export const nadeSkillsApi = {
  getSkills: () => apiClient.get<NadeSkill[]>(API_ENDPOINTS.nadeSkills),
  /** Declares the signed-in member's level; null withdraws it. */
  setSkill: (nadeId: string, level: NadeSkillLevel | null) =>
    apiClient.put<void>(API_ENDPOINTS.nadeSkill(nadeId), { level }),
}
