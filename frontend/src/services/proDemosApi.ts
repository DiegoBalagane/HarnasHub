import { API_ENDPOINTS, UPLOAD_TIMEOUTS } from '../constants'
import { apiClient } from './apiClient'
import type { JobAccepted } from './jobsApi'
import type { TrainingDemo } from './modelApi'
import type { MapName } from './nadesApi'

/** An upload that is queued, running, failed, a duplicate or added with a warning. */
export interface ProDemoJob {
  jobId: string
  fileName: string | null
  status: 'Queued' | 'Running' | 'Succeeded' | 'Failed'
  progress: number
  stage: string | null
  error: string | null
  duplicateReason: string | null
  warning?: string | null
  createdAtUtc: string
}

/** Stored pro demos plus recent uploads that are not among them. */
export interface ProDemos {
  storageConfigured: boolean
  demos: TrainingDemo[]
  jobs: ProDemoJob[]
}

/** One reference value; no median means too few players. A null map is all maps. */
export interface ProBenchmarkValue {
  map: MapName | null
  side: 'T' | 'CT'
  metric: string
  variant: string | null
  median: number | null
  percentile25: number | null
  percentile75: number | null
  /** Counted from the small sample level, not from the metric's full minimum. */
  smallSample: boolean
  players: number
  playersSeen: number
  samples: number
  minimumSample: number
}

/** The stored reference values with what they were counted from. */
export interface ProBenchmarks {
  minimumPlayers: number
  /** Events a player needs to count towards a small-sample value. */
  minimumPlayerSample: number
  /** Events all counted players need together in a small sample. */
  minimumTotalSample: number
  demoCount: number
  values: ProBenchmarkValue[]
}

/** One map's pro demos and what is still missing. */
export interface ProMapCoverage {
  map: MapName
  demos: number
  series: number
  status: 'None' | 'Few' | 'Enough' | 'Good'
  demosNeeded: number
  seriesNeeded: number
}

/** How well the maps are covered with pro demos, maps with gaps first. */
export interface ProCoverage {
  /** Demos per map worth aiming for. */
  goal: number
  /** Demos added earlier that are still being computed. */
  pendingDemos: number
  maps: ProMapCoverage[]
}

export const proDemosApi = {
  getDemos: () => apiClient.get<ProDemos>(API_ENDPOINTS.admin.proDemos.list),
  /** Starts the analysis job (result: TrainingDemoAnalysis) of a file already uploaded to storage. */
  analyzeDemo: (objectKey: string, playedAtUtc: string, source: string, fileName: string) =>
    apiClient.post<JobAccepted>(
      API_ENDPOINTS.admin.proDemos.list,
      { objectKey, playedAtUtc, source, fileName },
      UPLOAD_TIMEOUTS.requestMs,
    ),
  updateDemo: (id: string, playedAtUtc: string, source: string) =>
    apiClient.put<TrainingDemo>(API_ENDPOINTS.admin.proDemos.demoById(id), { playedAtUtc, source }),
  deleteDemo: (id: string) => apiClient.delete<void>(API_ENDPOINTS.admin.proDemos.demoById(id)),
  dismissJob: (jobId: string) => apiClient.delete<void>(API_ENDPOINTS.admin.proDemos.failedJob(jobId)),
  getBenchmarks: () => apiClient.get<ProBenchmarks>(API_ENDPOINTS.admin.proDemos.benchmarks),
  getCoverage: () => apiClient.get<ProCoverage>(API_ENDPOINTS.admin.proDemos.coverage),
}
