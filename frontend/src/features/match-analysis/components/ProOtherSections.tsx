import { memo } from 'react'
import type { ProTeamComparison, ProVerdict } from '../../../services/matchAnalysisApi'
import { ProInsightCard } from './ProInsightCard'

const sections: { verdict: ProVerdict; title: string }[] = [
  { verdict: 'Different', title: 'Inaczej niż pro' },
  { verdict: 'TooFewRounds', title: 'Za mało rund, żeby ocenić' },
]

/** The comparisons that are neither good nor bad, folded away. */
export const ProOtherSections = memo(function ProOtherSections({
  comparisons,
  mapName,
}: {
  comparisons: ProTeamComparison[]
  mapName: string | null | undefined
}) {
  return sections.map(({ verdict, title }) => {
    const items = comparisons.filter((item) => item.verdict === verdict)
    if (items.length === 0) return null

    return (
      <details key={verdict} className="min-w-0">
        <summary className="flex min-h-11 cursor-pointer items-center font-medium">
          {title} ({items.length})
        </summary>
        <ul className="grid gap-2 md:grid-cols-2">
          {items.map((item) => (
            <ProInsightCard key={item.code} comparison={item} mapName={mapName} />
          ))}
        </ul>
      </details>
    )
  })
})
