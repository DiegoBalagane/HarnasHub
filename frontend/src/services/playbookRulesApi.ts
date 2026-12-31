import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { MapName } from './nadesApi'

/** What a team rule is about, mirrors the backend PlaybookRuleTopic enum. */
export type PlaybookRuleTopic =
  'DefaultCt' | 'DefaultT' | 'Economy' | 'AntiEco' | 'Retake' | 'PostPlant' | 'Comms'

export interface PlaybookRule {
  topic: PlaybookRuleTopic
  /** Null for a rule of every map. */
  mapName: MapName | null
  text: string
  updatedAtUtc: string
}

export interface SetPlaybookRulePayload {
  mapName: MapName | null
  topic: PlaybookRuleTopic
  /** Empty removes the rule. */
  text: string
}

export const playbookRulesApi = {
  /** The general rules together with those of the map. */
  getRules: (mapName: MapName) => apiClient.get<PlaybookRule[]>(API_ENDPOINTS.playbookRules.list(mapName)),
  setRule: (payload: SetPlaybookRulePayload) => apiClient.put<void>(API_ENDPOINTS.playbookRules.set, payload),
}
