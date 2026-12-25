import { formatMetric } from '../match-analysis/labels'
import type { TrainingDemo } from '../../services/modelApi'

/** A date field's value (YYYY-MM-DD) as noon UTC, so no time zone moves it to another day. */
export const dateToUtc = (day: string) => `${day}T12:00:00Z`

/** Map name of a demo, the raw one for a map outside the pool. */
export const demoName = (demo: TrainingDemo) => demo.mapName ?? demo.rawMapName ?? 'nieznana mapa'

/** "KAST (CT)" or "Clutche (T, 1v1)". */
export const metricTitle = (metric: string, side: string, variant: string | null) =>
  formatMetric([metric, side, variant].filter(Boolean).join(':'))

// Per-round numbers and counts per flash; everything else is a share or dollars.
const decimalMetrics = [
  'EnemiesPerFlash',
  'TeamBlindsPerFlash',
  'FullBuyDifferential',
  'AwpDifferential',
  'Adr',
]

/** A metric value in its own unit: percent for shares, dollars or a number otherwise. */
export function formatValue(metric: string, value: number): string {
  if (metric === 'UnusedGrenadeValue') return `$${Math.round(value)}`
  if (decimalMetrics.includes(metric)) return value.toFixed(metric === 'Adr' ? 1 : 2)
  return `${Math.round(value * 100)}%`
}
