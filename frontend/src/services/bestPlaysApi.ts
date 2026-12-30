import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'
import type { MapSide } from './mapStrategyApi'
import type { GrenadeType, MapName } from './nadesApi'
import type { TeamRole } from './rosterApi'
import type { EconomyType, TacticPlayer, TacticStep, TacticThrow, TacticThrowLineup } from './tacticsApi'

/** How the win chance was computed: the trained round model or the frequency table. */
export type ChanceSource = 'Model' | 'Table'

/** How much a result can be trusted; an example is one round of one match, not a repeated pattern. `Frequent` is a
 * pistol, eco or force play seen often, which says nothing about winning. */
export type EvidenceLevel = 'Confirmed' | 'Preliminary' | 'Example' | 'Frequent'

/** Which rounds of the studied side are searched; `Any` is force and full buys without pistol rounds, `Eco` includes
 * semi-eco. */
export type RoundKind = 'Any' | 'Pistol' | 'Eco' | 'Force' | 'Full'

/** Shape of the result this interface reads; older stored results are treated as expired. */
export const BEST_PLAYS_VERSION = 3

/** A value (fraction of one) with its 95% interval; the bounds are null with too few series. */
export interface Estimate {
  value: number
  low: number | null
  high: number | null
}

/** One recommended grenade; positions are radar fractions, effect numbers are per throw and null when not collected. */
export interface BestNade {
  id: number
  type: GrenadeType
  title: string
  purpose: string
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
  lineup: TacticThrowLineup | null
  existingNadeId: string | null
  wins: number
  /** All rounds of the asked kind that were searched. */
  totalRounds: number
}

/** A player of a generated tactic, with the role the demo suggests for them. */
export interface BestPlayer extends TacticPlayer {
  suggestedRole: TeamRole
}

/** A throw of a generated tactic. */
export interface BestThrow extends TacticThrow {
  /** Part of the pattern's rounds it was thrown in; null for an example. */
  share: number | null
  /** What it measurably did in the shown round. */
  effect: string | null
}

export interface BestStep extends Omit<TacticStep, 'throws'> {
  throws: BestThrow[]
}

/** One recommended tactic: a real round standing for a pattern of `rounds` rounds. An example has no other numbers;
 * `plantShare` and `mainSite` are given for the T side only. */
export interface BestTactic {
  id: number
  name: string
  economy: EconomyType
  evidence: EvidenceLevel
  players: BestPlayer[]
  steps: BestStep[]
  /** The pro demo and round the steps are taken from. */
  demoId: string
  roundNumber: number
  rounds: number
  wins: number | null
  series: number | null
  expectedWinRate: number | null
  winDifference: Estimate | null
  mainSite: string | null
  plantShare: number | null
  /** All rounds of the asked kind that were searched. */
  totalRounds: number
  /** False when the shown round was lost, which only pistol, eco and force plays allow. */
  modelWon: boolean
}

/** The result of one generation; a shortage sentence is set when fewer results exist than were asked for. */
export interface BestPlays {
  version: number
  mapName: MapName
  side: MapSide
  roundKind: RoundKind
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
  nadeCount: number
  tacticCount: number
  roundKind: RoundKind
}

export const bestPlaysApi = {
  /** Starts a background job whose result is {@link BestPlays}. */
  generate: (payload: GenerateBestPlaysPayload) =>
    apiClient.post<JobAccepted>(API_ENDPOINTS.bestPlaysGenerate, payload),
}
