import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'
import type { MapName } from './nadesApi'

/** One uploaded pro demo. */
export interface TrainingDemo {
  id: string
  mapName: MapName | null
  rawMapName: string | null
  roundsCount: number
  playedAtUtc: string
  source: string
  createdAtUtc: string
  /** False for a map outside the pool or a demo uploaded before reference values existed. */
  hasBenchmarks: boolean
  /** Null for a demo uploaded before file names were kept. */
  fileName: string | null
}

/** The demo list plus the totals the training button depends on. */
export interface TrainingDemos {
  storageConfigured: boolean
  demos: TrainingDemo[]
  maps: { map: MapName; demos: number }[]
  ownMatchCount: number
  matchCount: number
  roundCount: number
  minimumMatches: number
  minimumRounds: number
  recommendedDemosPerMap: number
  canTrain: boolean
}

export type ReadinessStage =
  | 'StorageMissing'
  | 'CollectingData'
  | 'ReadyToTrain'
  | 'Training'
  | 'GateFailed'
  | 'ReadyToActivate'
  | 'Active'
  | 'ActiveIncompatible'

/** Usable data against the minimum training needs. */
export interface ReadinessCount {
  have: number
  need: number
  missing: number
}

/** How far the team is from a working model and what to do next. */
export interface ModelReadiness {
  stage: ReadinessStage
  matches: ReadinessCount
  rounds: ReadinessCount
  series: number
  proDemos: number
  ownMatches: number
  ownMatchesUnusable: { count: number; reason: string }[]
  /** Null when nothing was trained yet. */
  matchesSinceLastTraining: number | null
  failedChecks: { check: GateCheck; reason: string; advice: string }[]
  ownMatchesReadyForKeyMoments: number
  nextStep: string
}

/** Result of one analysis job: a new demo, or the reason it was not added. */
export interface TrainingDemoAnalysis {
  demo: TrainingDemo | null
  duplicateReason: string | null
  warning: string | null
}

export type GateCheck =
  | 'MinimumData'
  | 'MinimumTestMatches'
  | 'BeatsBaseline'
  | 'BeatsConstant'
  | 'Calibration'
  | 'OwnMatches'
  | 'NotWorseThanActive'

/** One condition of switching a version on, explained in Polish. */
export interface GateCriterion {
  check: GateCheck
  status: 'Passed' | 'Failed' | 'NotApplicable' | 'Warning'
  reason: string
}

/** Predictions in one band against how often T really won. */
export interface CalibrationBin {
  from: number
  to: number
  meanPredicted: number
  observed: number
  rounds: number
}

/** Test results of one version. */
export interface ModelEvaluation {
  testMatches: number
  testOwnMatches: number
  testRounds: number
  modelLogLoss: number | null
  baselineLogLoss: number | null
  constantLogLoss: number | null
  calibrationError: number | null
  activeLogLoss: number | null
  calibration: CalibrationBin[]
  criteria: GateCriterion[]
}

/** One trained version. */
export interface ModelVersion {
  id: string
  number: number
  createdAtUtc: string
  demoCount: number
  matchCount: number
  roundCount: number
  ownMatchCount: number
  passed: boolean
  isActive: boolean
  compatible: boolean
  /** True for an older version fitted on our matches too; it cannot be switched on. */
  learnedFromOwnMatches?: boolean
  evaluation: ModelEvaluation | null
}

/** Versions newest first, and the training in progress. */
export interface ModelVersions {
  versions: ModelVersion[]
  trainingJobId: string | null
}

export const modelApi = {
  getDemos: () => apiClient.get<TrainingDemos>(API_ENDPOINTS.admin.model.demos),
  getReadiness: () => apiClient.get<ModelReadiness>(API_ENDPOINTS.admin.model.readiness),
  train: () => apiClient.post<JobAccepted>(API_ENDPOINTS.admin.model.train, {}),
  cancelTraining: () => apiClient.post<void>(API_ENDPOINTS.admin.model.cancelTraining, {}),
  getVersions: () => apiClient.get<ModelVersions>(API_ENDPOINTS.admin.model.versions),
  activate: (id: string) => apiClient.post<void>(API_ENDPOINTS.admin.model.activate(id), {}),
  deactivate: () => apiClient.post<void>(API_ENDPOINTS.admin.model.deactivate, {}),
}
