import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'
import type { MapName } from './nadesApi'
import type { MapTendencies } from './opponentDemosApi'
import type { ConfidenceLevel, FaceitPlayer } from './opponentReportApi'

export type FindingCategory = 'T' | 'CT' | 'Economy' | 'Grenades' | 'Players'
export type DemoSourceKind = 'Match' | 'Upload' | 'FaceitDownload'
export type DemoSourceStatus = 'Included' | 'Duplicate' | 'TeamUnknown' | 'Unreadable' | 'MapOutsidePool'

export interface OpponentDemoSummary {
  storageConfigured: boolean
  matches: number
  matchesWithDemo: number
  includedDemos: number
  rounds: number
}

/** One demo of the opponent: our match (`sourceId` is the result id) or an uploaded one (the demo id). */
export interface OpponentDemoSource {
  kind: DemoSourceKind
  sourceId: string
  mapName: MapName | null
  playedAtUtc: string | null
  roundsCount: number
  ourScore: number | null
  opponentScore: number | null
  status: DemoSourceStatus
}

/** A conclusion with the sample behind it: `count` of `sample` `unit` across `demos` demos. */
export interface OpponentFinding {
  key: string
  category: FindingCategory
  mapName: MapName | null
  text: string
  count: number
  sample: number
  unit: string
  demos: number
  confidence: ConfidenceLevel
}

export interface OpponentDemoPlayer {
  steamId64: string
  name: string
  rounds: number
  demos: number
  matchesAgainstUs: number
  maps: MapName[]
  kills: number
  openingDuels: number
  openingWins: number
  awpKills: number
  clutchAttempts: number
  clutchWins: number
  lastSeenAtUtc: string | null
  faceit: FaceitPlayer | null
}

/** Everything the opponent's demos tell; the one source of demo numbers for every tab. */
export interface OpponentDemoInsights {
  summary: OpponentDemoSummary
  sources: OpponentDemoSource[]
  findings: OpponentFinding[]
  maps: MapTendencies[]
  players: OpponentDemoPlayer[]
}

export type FaceitLookupStatus = 'Found' | 'NotFound' | 'Failed'

export interface OpponentFaceitAccount {
  steamId64: string
  status: FaceitLookupStatus
  nickname: string | null
  elo: number | null
  skillLevel: number | null
}

export interface OpponentFaceitLookup {
  players: OpponentFaceitAccount[]
  complete: boolean
}

export type OpponentAiStatus =
  'Ready' | 'NotGenerated' | 'NotConfigured' | 'CostLimitExceeded' | 'Failed' | 'NotEnoughData'

export interface OpponentAiPoint {
  text: string
  evidence: { id: string; count: number; sample: number }[]
  confidence: ConfidenceLevel
}

export interface OpponentAiSummary {
  status: OpponentAiStatus
  generatedAtUtc: string | null
  points: OpponentAiPoint[]
}

export const opponentDemoInsightsApi = {
  getInsights: (name: string) =>
    apiClient.get<OpponentDemoInsights>(API_ENDPOINTS.opponents.demoInsights(name)),
  findOnFaceit: (opponentName: string) =>
    apiClient.post<OpponentFaceitLookup>(API_ENDPOINTS.opponents.faceitPlayerLookup, { opponentName }),
  getAiSummary: (name: string) => apiClient.get<OpponentAiSummary>(API_ENDPOINTS.opponents.aiSummary(name)),
  /** Starts a background job (result: OpponentAiSummary). */
  generateAiSummary: (name: string) =>
    apiClient.post<JobAccepted>(API_ENDPOINTS.opponents.aiSummary(name), {}),
}
