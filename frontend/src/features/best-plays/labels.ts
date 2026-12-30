import type { Estimate, TacticPosition } from '../../services/bestPlaysApi'
import { plural } from '../opponentReport/demoLabels'

/** Fixed sentence shown above every result. */
export const DISCLAIMER = 'To zależności z rozegranych rund, nie dowód, że granat lub taktyka wygrywa rundę.'

const decimal = new Intl.NumberFormat('pl-PL', { maximumFractionDigits: 1 })

/** Fraction of one as a whole percentage, e.g. "54%". */
export const formatPercent = (fraction: number) => `${Math.round(fraction * 100)}%`

/** Signed percentage points of a fraction, e.g. "+4" or "−1,5". */
export function formatPoints(fraction: number): string {
  const points = Math.round(fraction * 1000) / 10
  const sign = points > 0 ? '+' : points < 0 ? '−' : ''
  return `${sign}${decimal.format(Math.abs(points))}`
}

/** "od −1 do +9 p.p.", or why there is no interval. */
export function formatInterval({ low, high }: Estimate): string {
  return low === null || high === null
    ? 'za mało serii, by podać przedział'
    : `od ${formatPoints(low)} do ${formatPoints(high)} p.p.`
}

/** "34 rundy · 12 serii". */
export const formatSample = (rounds: number, series: number) =>
  `${rounds} ${plural(rounds, 'runda', 'rundy', 'rund')} · ${series} ${plural(series, 'seria', 'serie', 'serii')}`

/** Per-throw number, "brak danych" when it was not collected. */
export const formatPerThrow = (value: number | null) =>
  value === null ? 'brak danych' : `${decimal.format(value)} na rzut`

/** Zone and share of rounds of a position, used on the card and as the saved point's description. */
export const positionLabel = ({ zone, share }: TacticPosition) =>
  `${zone ?? 'Pozycja'} (${formatPercent(share)} rund)`
