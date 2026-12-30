import { API_ENDPOINTS, UPLOAD_TIMEOUTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'
import type { GrenadeType, MapName } from './nadesApi'
import type { MapSide } from './mapStrategyApi'
import type { TeamRole } from './rosterApi'

/** Round economy a tactic is designed for, mirrors the backend EconomyType enum. */
export type EconomyType = 'Eco' | 'ForceBuy' | 'FullBuy' | 'AntiEco'

export type TacticPhase =
  | 'Setup'
  | 'MidControl'
  | 'MapControl'
  | 'ExecuteA'
  | 'ExecuteB'
  | 'Plant'
  | 'PostPlant'
  | 'Rotation'
  | 'Hold'
  | 'Retake'
  | 'Other'

export type ThrowStyle = 'Standing' | 'Walking' | 'Running' | 'Jumping'

/** One of the five places of a tactic. */
export interface TacticPlayer {
  /** 1 to 5. */
  slot: number
  label: string
  task: string | null
  assignedUserId?: string | null
  assignedRole?: TeamRole | null
}

/** A player's spot at the start of a step. Coordinates are radar fractions in [0,1]. */
export interface TacticStepPosition {
  slot: number
  x: number
  y: number
  /** Waypoints towards the next step as x, y pairs; empty means a straight line. */
  path: number[]
  isRotation: boolean
  note: string | null
}

/** How the grenade was thrown, known when it came from a demo; x, y, z are world coordinates. */
export interface TacticThrowLineup {
  x: number
  y: number
  z: number
  pitch: number
  yaw: number
  movement: ThrowStyle
  crouched: boolean
  approachX: number | null
  approachY: number | null
}

/** A grenade thrown during a step. */
export interface TacticThrow {
  /** Who throws it; null when nobody is assigned. */
  slot: number | null
  type: GrenadeType
  throwX: number | null
  throwY: number | null
  landX: number
  landY: number
  second: number | null
  purpose: string | null
  nadeEntryId: string | null
  lineup: TacticThrowLineup | null
}

/** A radar note of a step. */
export interface TacticPoint {
  /** Radar-relative fraction in [0,1], measured from the left edge. */
  x: number
  /** Radar-relative fraction in [0,1], measured from the top edge. */
  y: number
  description: string | null
  nadeEntryId: string | null
  assignedUserId?: string | null
  assignedRole?: TeamRole | null
}

/** A stretch of the round from its own second to the start of the next step. */
export interface TacticStep {
  phase: TacticPhase
  /** Seconds since the end of freeze time; null when unknown. */
  second: number | null
  title: string
  description: string | null
  bombX: number | null
  bombY: number | null
  positions: TacticStepPosition[]
  throws: TacticThrow[]
  points: TacticPoint[]
}

/** The content of a tactic, the same shape when read and saved. Array order is the order of the items. */
export interface TacticContent {
  players: TacticPlayer[]
  steps: TacticStep[]
}

export type MyTacticTaskKind = 'Player' | 'Throw' | 'Position' | 'Point'

/** Something a saved tactic asks of the signed-in member. The step fields are null for the `Player` kind. */
export interface MyTacticTask {
  tacticId: string
  tacticName: string
  mapName: MapName
  side: MapSide
  playerLabel: string | null
  stepNumber: number | null
  stepTitle: string | null
  second: number | null
  kind: MyTacticTaskKind
  description: string | null
  nadeTitle: string | null
}

export interface Tactic {
  id: string
  mapName: MapName
  side: MapSide
  name: string
  economy: EconomyType
  note: string | null
  createdByUserId: string
  stepCount: number
  throwCount: number
}

export interface TacticDetail extends TacticContent {
  id: string
  mapName: MapName
  side: MapSide
  name: string
  economy: EconomyType
  note: string | null
  createdByUserId: string
  /** The player slots of the signed-in member. */
  mySlots: number[]
}

export interface CreateTacticPayload extends Partial<TacticContent> {
  mapName: MapName
  side: MapSide
  name: string
  economy: EconomyType
  note?: string | null
  /** Creates a library entry for every throw with a start and no entry yet. */
  addThrowsToNadeLibrary?: boolean
}

/** Replaces the whole tactic. */
export interface UpdateTacticPayload extends TacticContent {
  name: string
  economy: EconomyType
  note?: string | null
}

/** One grenade thrown in a demo round; positions are radar fractions in [0,1]. */
export interface DemoNade {
  id: number
  type: GrenadeType
  throwerName: string
  /** SteamID64 as a string — it exceeds JavaScript's safe-integer range. */
  throwerSteamId: string | null
  side: MapSide
  throwX: number
  throwY: number
  landX: number
  landY: number
  secondsIntoRound: number
}

/** One demo round with the score after it (per side) and its grenades. */
export interface DemoNadeRound {
  number: number
  winnerSide: MapSide | null
  terroristScore: number
  counterTerroristScore: number
  grenades: DemoNade[]
}

/** Every round of a parsed demo, returned by the extract step of the import wizard. */
export interface DemoNades {
  mapName: MapName
  rounds: DemoNadeRound[]
}

/** One grenade selected for import. */
export interface ImportedNadeInput {
  type: GrenadeType
  throwerName: string
  throwX: number
  throwY: number
  landX: number
  landY: number
  secondsIntoRound: number
  /** Overrides the generated nade title (max 100 characters). */
  title?: string
  /** Overrides the generated nade description (max 300 characters). */
  description?: string
}

/** A player position saved as a point of the first step. */
export interface ImportedPositionInput {
  x: number
  y: number
  description?: string
}

export interface ImportTacticFromDemoPayload {
  mapName: MapName
  side: MapSide
  name: string
  economy: EconomyType
  note?: string | null
  grenades: ImportedNadeInput[]
  addToNadeLibrary: boolean
  /** At most five. */
  positions?: ImportedPositionInput[]
}

export const tacticsApi = {
  getMyTasks: (mapName?: MapName) => apiClient.get<MyTacticTask[]>(API_ENDPOINTS.tactics.myTasks(mapName)),
  /** Parses a demo already uploaded through the presigned demo upload; the server deletes the object afterwards. */
  /** Starts a background job (result: DemoNades) parsing a presigned-uploaded demo. */
  extractDemoNades: (objectKey: string) =>
    apiClient.post<JobAccepted>(
      API_ENDPOINTS.tactics.importDemoExtract,
      { objectKey },
      UPLOAD_TIMEOUTS.requestMs,
    ),
  importFromDemo: (payload: ImportTacticFromDemoPayload) =>
    apiClient.post<TacticDetail>(API_ENDPOINTS.tactics.importDemo, payload),
  getTactics: (filters: { mapName?: MapName; side?: MapSide; economy?: EconomyType }) => {
    const params = new URLSearchParams()
    if (filters.mapName) params.set('mapName', filters.mapName)
    if (filters.side) params.set('side', filters.side)
    if (filters.economy) params.set('economy', filters.economy)
    const query = params.toString()
    return apiClient.get<Tactic[]>(`${API_ENDPOINTS.tactics.list}${query ? `?${query}` : ''}`)
  },
  getTacticDetail: (tacticId: string) => apiClient.get<TacticDetail>(API_ENDPOINTS.tactics.byId(tacticId)),
  createTactic: (payload: CreateTacticPayload) =>
    apiClient.post<TacticDetail>(API_ENDPOINTS.tactics.list, payload),
  updateTactic: (tacticId: string, payload: UpdateTacticPayload) =>
    apiClient.put<TacticDetail>(API_ENDPOINTS.tactics.byId(tacticId), payload),
  deleteTactic: (tacticId: string) => apiClient.delete<void>(API_ENDPOINTS.tactics.byId(tacticId)),
}
