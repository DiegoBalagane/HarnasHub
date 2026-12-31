import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'
import type { MatchInsight, ProStatus, ProTeamComparison } from './matchAnalysisApi'

/** Verdicts coaches gave to one insight type in other matches. */
export interface InsightRatingTally {
  accurate: number
  inaccurate: number
  irrelevant: number
  total: number
}

/** A ranked insight of the summary. */
export interface SummaryInsight extends MatchInsight {
  weight: number
  ratings: InsightRatingTally
}

/** One thing to practise with the evidence it comes from. */
export interface PracticeItem {
  code: string
  title: string
  exercise: string
  insightTitle: string
  rounds: number[]
}

/** Rule-based summary of one match. */
export interface MatchSummary {
  status: 'Ready' | 'TeamUnknown'
  rulesVersion: number
  overview: string | null
  wentWell: SummaryInsight[]
  wentBadly: SummaryInsight[]
  practice: PracticeItem[]
  /** Every measure next to pro teams, also those without a verdict. */
  comparisons?: ProTeamComparison[]
  proStatus?: ProStatus | null
}

/** Read access to the summary of one match. */
export const matchSummaryApi = {
  get: (matchResultId: string) => apiClient.get<MatchSummary>(API_ENDPOINTS.matchSummary(matchResultId)),
}
