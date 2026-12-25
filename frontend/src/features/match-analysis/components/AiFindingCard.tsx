import { memo } from 'react'
import type { AiFinding } from '../../../services/aiInsightsApi'
import type { InsightRating, RateInsightInput } from '../../../services/insightRatingsApi'
import { aiConfidenceLabels, formatAiEvidence, insightToneStyles } from '../labels'
import { InsightRatingControls } from './InsightRatingControls'

interface AiFindingCardProps {
  finding: AiFinding
  /** The caller's saved rating of this finding, if any. */
  rating: InsightRating | undefined
  /** False until the saved ratings are loaded. */
  canRate: boolean
  saving: boolean
  onRate: (input: RateInsightInput) => void
  onOpenRound: (roundNumber: number) => void
}

/** One AI finding with its evidence (metric numbers, rounds opening the 2D replay, confidence) and rating buttons. */
export const AiFindingCard = memo(function AiFindingCard({
  finding,
  rating,
  canRate,
  saving,
  onRate,
  onOpenRound,
}: AiFindingCardProps) {
  const tone = finding.type === 'improve' ? 'Negative' : 'Positive'

  return (
    <li className={`min-w-0 rounded-md border p-3 ${insightToneStyles[tone]}`}>
      <p className="text-sm break-words">{finding.text}</p>
      <ul className="mt-2 text-xs text-text-muted">
        {finding.metrics.map((metric) => (
          <li key={metric.id}>{formatAiEvidence(metric)}</li>
        ))}
      </ul>
      <p className="mt-1 text-xs text-text-muted">
        Pewność: {aiConfidenceLabels[finding.confidence]}
        {finding.confidence === 'low' && ' — mała próba, to jeszcze nie nawyk'}
      </p>
      <div className="mt-2 flex flex-wrap items-center gap-1 text-xs">
        <span className="text-text-subtle">Rundy:</span>
        {finding.rounds.map((round) => (
          <button
            key={round}
            type="button"
            aria-label={`Odtwórz rundę ${round}`}
            onClick={() => onOpenRound(round)}
            className="min-w-8 rounded-md border border-surface-border px-2 py-1 text-primary-400 hover:border-control-border"
          >
            {round}
          </button>
        ))}
      </div>
      {canRate && (
        <InsightRatingControls insightCode={finding.key} rating={rating} saving={saving} onRate={onRate} />
      )}
    </li>
  )
})
