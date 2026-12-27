import { memo } from 'react'
import type { ProComparison } from '../../../services/matchSummaryApi'
import { formatValue, metricTitle } from '../../proDemos/labels'

/** Our team's shares in this match next to the pro players' values; nothing without values. */
export const ProComparisonList = memo(function ProComparisonList({
  comparisons,
}: {
  comparisons: ProComparison[]
}) {
  if (comparisons.length === 0) {
    return (
      <p className="text-xs text-text-subtle">
        Brak porównania z demkami pro: nie ma jeszcze wartości odniesienia dla metryk tego meczu albo w meczu
        było za mało rund naszej drużyny.
      </p>
    )
  }

  return (
    <section className="flex min-w-0 flex-col gap-2">
      <h3 className="font-medium">My a pro</h3>
      <p className="text-sm text-text-muted">
        Jeden mecz to mała próba, więc bez ocen. Zakres obejmuje środkową połowę graczy pro.
      </p>
      <ul className="grid gap-2 md:grid-cols-2">
        {comparisons.map((item) => {
          const format = (value: number) => formatValue(item.metric, value)
          return (
            <li
              key={`${item.metric}:${item.side}:${item.variant}`}
              className="rounded-lg bg-surface-raised px-3 py-2"
            >
              <p className="text-sm text-text">
                {metricTitle(item.metric, item.side, item.variant)}: my {format(item.ourValue)}, pro mediana{' '}
                {format(item.proMedian)}
              </p>
              <p className="text-xs text-text-muted">
                nasza próba: {item.ourSample} · pro 25–75: {format(item.proPercentile25)}–
                {format(item.proPercentile75)}, graczy: {item.proPlayers}, próbki: {item.proSamples}
                {item.allMaps && ' · wszystkie mapy'}
                {item.smallSample && ' · mała próba'}
              </p>
            </li>
          )
        })}
      </ul>
    </section>
  )
})
