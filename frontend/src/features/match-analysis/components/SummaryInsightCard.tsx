import { memo } from 'react'
import type { InsightRating, RateInsightInput } from '../../../services/insightRatingsApi'
import type { InsightRatingTally, SummaryInsight } from '../../../services/matchSummaryApi'
import { insightToneStyles } from '../labels'
import { InsightRatingControls } from './InsightRatingControls'
import { ProInsightCard } from './ProInsightCard'
import { RoundButtons } from './RoundButtons'
import { SmallSampleNote } from './SmallSampleNote'

interface SummaryInsightCardProps {
  insight: SummaryInsight
  mapName?: string | null
  /** The caller's saved rating of this insight, if any. */
  rating: InsightRating | undefined
  /** False until the saved ratings are loaded. */
  canRate: boolean
  saving: boolean
  onRate: (input: RateInsightInput) => void
  onOpenRound: (roundNumber: number, title: string) => void
}

function ratingLine({ total, accurate, inaccurate, irrelevant }: InsightRatingTally): string {
  return total === 0
    ? 'Brak ocen z innych meczów: kolejność wynika z samych rund.'
    : `Oceny z innych meczów: ${total} (trafny ${accurate}, nietrafny ${inaccurate}, nieistotny ${irrelevant})`
}

/** One insight of the summary with its rounds, the ratings behind its position and the rating buttons. */
export const SummaryInsightCard = memo(function SummaryInsightCard({
  insight,
  mapName,
  rating,
  canRate,
  saving,
  onRate,
  onOpenRound,
}: SummaryInsightCardProps) {
  const controls = (
    <>
      <p className="mt-2 text-xs text-text-subtle">{ratingLine(insight.ratings)}</p>
      {canRate && (
        <InsightRatingControls insightCode={insight.code} rating={rating} saving={saving} onRate={onRate} />
      )}
    </>
  )

  if (insight.comparison) {
    return (
      <ProInsightCard
        comparison={insight.comparison}
        mapName={mapName}
        title={insight.title}
        detail={insight.detail}
        isSmallSample={insight.isSmallSample}
        rounds={insight.rounds}
        onOpenRound={(round) => onOpenRound(round, insight.title)}
      >
        {controls}
      </ProInsightCard>
    )
  }

  return (
    <li className={`min-w-0 rounded-xl border p-3 break-words ${insightToneStyles[insight.tone]}`}>
      <p className="font-medium">{insight.title}</p>
      {insight.isSmallSample && <SmallSampleNote />}
      <p className="mt-1 text-sm text-text-muted">{insight.detail}</p>
      <RoundButtons rounds={insight.rounds} onOpenRound={(round) => onOpenRound(round, insight.title)} />
      {controls}
    </li>
  )
})
