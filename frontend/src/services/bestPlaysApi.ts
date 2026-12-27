import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'
import type { MapSide } from './mapStrategyApi'
import type { GrenadeType, MapName } from './nadesApi'
import type { EconomyType } from './tacticsApi'

/** Whose demos are read, mirrors the backend PlaySource enum. */
export type PlaySource = 'Pro' | 'Own'

/** How the win chance was computed: the trained round model or the frequency table. */
export type ChanceSource = 'Model' | 'Table'

/** How much a result can be trusted. */
export type EvidenceLevel = 'Confirmed' | 'Preliminary'

/** A value (fraction of one) with its 95% interval; the bounds are null with too few series. */
export interface Estimate {
  value: number
  low: number | null
  high: number | null
}

/** Where to stand and aim: feet position in world units and view angles in degrees. */
export interface Lineup {
  x: number
  y: number
  z: number
  pitch: number
  yaw: number
  movement: 'Standing' | 'Walking' | 'Running' | 'Jumping'
  crouched: boolean
}

/** One recommended grenade; positions are radar fractions, effect numbers are per throw and null when not collected. */
export interface BestNade {
  id: number
  type: GrenadeType
  title: string
  description: string
  throwX: number
  throwY: number
  landX: number
  landY: number
  throwZone: string | null
  landZone: string | null
  medianSecond: number
  rounds: number
  series: number
  chanceChange: Estimate
  winRate: number
  expectedWinRate: number
  enemiesBlinded: number | null
  teammatesBlinded: number | null
  damage: number | null
  evidence: EvidenceLevel
  lineup: Lineup | null
  existingNadeId: string | null
}

/** One grenade of a recommended tactic. */
export interface TacticNade {
  type: GrenadeType
  title: string
  description: string
  throwX: number
  throwY: number
  landX: number
  landY: number
  second: number
}

/** A place players stood in, with the share of the tactic's rounds it was occupied in. */
export interface TacticPosition {
  x: number
  y: number
  zone: string | null
  share: number
}

/** One recommended tactic; `plantShare` and `mainSite` are given for the T side only. */
export interface BestTactic {
  id: number
  name: string
  economy: EconomyType
  note: string
  nades: TacticNade[]
  positions: TacticPosition[]
  rounds: number
  series: number
  winRate: number
  expectedWinRate: number
  winDifference: Estimate
  plantShare: number | null
  mainSite: string | null
  evidence: EvidenceLevel
}

/** The result of one generation; a shortage sentence is set when fewer results exist than were asked for. */
export interface BestPlays {
  mapName: MapName
  side: MapSide
  source: PlaySource
  chanceSource: ChanceSource
  modelVersion: number | null
  matches: number
  skippedMatches: number
  series: number
  rounds: number
  nades: BestNade[]
  tactics: BestTactic[]
  nadesShortage: string | null
  tacticsShortage: string | null
}

export interface GenerateBestPlaysPayload {
  mapName: MapName
  side: MapSide
  source: PlaySource
  nadeCount: number
  tacticCount: number
}

export const bestPlaysApi = {
  /** Starts a background job whose result is {@link BestPlays}. */
  generate: (payload: GenerateBestPlaysPayload) =>
    apiClient.post<JobAccepted>(API_ENDPOINTS.bestPlaysGenerate, payload),
}
