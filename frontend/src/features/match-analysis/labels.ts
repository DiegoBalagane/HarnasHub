import type { InsightVerdict } from '../../services/insightRatingsApi'
import type { BuyType, InsightTone, RoundEndReason } from '../../services/matchAnalysisApi'

/** Polish names of the coach verdicts. */
export const verdictLabels: Record<InsightVerdict, string> = {
  Accurate: 'Trafny',
  Inaccurate: 'Nietrafny',
  Irrelevant: 'Nieistotny',
}

/** Polish names of buy types. */
export const buyTypeLabels: Record<BuyType, string> = {
  Pistol: 'Pistolówka',
  Eco: 'Eco',
  SemiEco: 'Semi-eco',
  Force: 'Force',
  Full: 'Pełny zakup',
}

/** Compact badges for buy types in the round grid. */
export const buyTypeShort: Record<BuyType, string> = {
  Pistol: 'P',
  Eco: 'E',
  SemiEco: 'SE',
  Force: 'F',
  Full: '$',
}

/** Polish descriptions of how a round ended. */
export const endReasonLabels: Record<RoundEndReason, string> = {
  Other: 'Inny',
  BombExploded: 'Wybuch bomby',
  BombDefused: 'Rozbrojenie',
  Elimination: 'Eliminacja',
  TimeExpired: 'Koniec czasu',
  Surrender: 'Poddanie',
}

/** Formats seconds as m:ss. */
export function formatRoundTime(seconds: number): string {
  const whole = Math.max(0, Math.floor(seconds))
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`
}
/** Subtle card tint per insight tone: a coloured left accent on a neutral card, so a list of problems doesn't read as a wall of red. */
export const insightToneStyles: Record<InsightTone, string> = {
  Negative: 'border-surface-border border-l-2 border-l-danger-500/70 bg-danger-950/10',
  Positive: 'border-surface-border border-l-2 border-l-success-500/70 bg-success-950/10',
  Neutral: 'border-surface-border bg-surface-card/40',
}

/** The tone in words, shown beside the tint; a neutral card needs none. */
export const insightToneLabels: Record<InsightTone, string | null> = {
  Negative: 'Do poprawy',
  Positive: 'Mocna strona',
  Neutral: null,
}

const metricLabels: Record<string, string> = {
  OpeningSuccess: 'Wygrane otwarcia',
  OpeningInvolvement: 'Udział w otwarciach',
  TradedDeaths: 'Pomszczone śmierci',
  TradeOpportunitiesUsed: 'Wykorzystane okazje do pomszczenia',
  IsolatedDeaths: 'Śmierci w izolacji',
  Kast: 'KAST',
  EarlyDeaths: 'Wczesne śmierci',
  DeathsAfterAdvantage: 'Śmierci po zdobyciu przewagi',
  Clutches: 'Clutche',
  PostPlant: 'Gra po plancie',
  Retake: "Retake'i",
  RepeatedDeathZone: 'Śmierci w tej samej strefie',
  EnemiesPerFlash: 'Oślepieni rywale na flash',
  FlashToKill: 'Flashe zakończone zabójstwem',
  TeamBlindsPerFlash: 'Oślepieni swoi na flash',
  LibraryGrenades: 'Granaty zgodne z biblioteką',
  FullBuyDifferential: 'Bilans na pełnym zakupie',
  AwpDifferential: 'Bilans z AWP',
  Adr: 'ADR',
  UnusedGrenadeValue: 'Wartość niewykorzystanych granatów',
}

/** "Clutche (T, 1v1)" from a metric id. */
export function formatMetric(id: string): string {
  const [name, ...qualifiers] = id.split(':')
  return `${metricLabels[name] ?? name} (${qualifiers.join(', ')})`
}
