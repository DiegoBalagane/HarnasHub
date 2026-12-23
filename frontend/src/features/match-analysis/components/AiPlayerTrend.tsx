import { memo } from 'react'
import type { MetricTrend, PlayerTrend } from '../../../services/aiInsightsApi'
import { formatAiMetric } from '../labels'

const directionStyles: Record<MetricTrend['direction'], { label: string; className: string }> = {
  Better: { label: '▲ lepiej', className: 'text-success-300' },
  Worse: { label: '▼ gorzej', className: 'text-danger-300' },
  Unclear: { label: 'bez wyraźnej zmiany', className: 'text-neutral-500' },
}

const share = (numerator: number, sample: number) => `${Math.round((numerator / sample) * 100)}%`

function TrendRow({ metric }: { metric: MetricTrend }) {
  const { label, className } = directionStyles[metric.direction]

  return (
    <li className="flex flex-wrap items-baseline justify-between gap-x-3">
      <span>{formatAiMetric(metric.id)}</span>
      <span className="text-neutral-400">
        {share(metric.previousNumerator, metric.previousSample)} →{' '}
        {share(metric.recentNumerator, metric.recentSample)} <span className={className}>{label}</span>
      </span>
    </li>
  )
}

/** A player's change between their recent matches and the ones before; clear changes first, the rest folded. */
export const AiPlayerTrend = memo(function AiPlayerTrend({ trend }: { trend: PlayerTrend | undefined }) {
  const clear = trend?.metrics.filter((m) => m.direction !== 'Unclear') ?? []
  const unclear = trend?.metrics.filter((m) => m.direction === 'Unclear') ?? []

  return (
    <div className="flex flex-col gap-1 text-xs">
      <h4 className="text-sm font-medium">Trend</h4>
      {!trend?.metrics.length ? (
        <p className="text-neutral-500">
          Za mało danych na trend
          {trend && ` (mecze: ${trend.recentMatches} ostatnich, ${trend.previousMatches} wcześniejszych)`}.
        </p>
      ) : (
        <>
          <p className="text-neutral-500">
            Ostatnie mecze ({trend.recentMatches}) wobec wcześniejszych ({trend.previousMatches}).
          </p>
          <ul className="flex flex-col gap-1">
            {clear.map((metric) => (
              <TrendRow key={metric.id} metric={metric} />
            ))}
          </ul>
          {unclear.length > 0 && (
            <details>
              <summary className="cursor-pointer text-neutral-500">
                Bez wyraźnej zmiany: {unclear.length}
              </summary>
              <ul className="mt-1 flex flex-col gap-1">
                {unclear.map((metric) => (
                  <TrendRow key={metric.id} metric={metric} />
                ))}
              </ul>
            </details>
          )}
        </>
      )}
    </div>
  )
})
