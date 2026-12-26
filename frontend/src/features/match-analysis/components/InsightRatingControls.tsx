import { useState } from 'react'
import type { InsightRating, InsightVerdict, RateInsightInput } from '../../../services/insightRatingsApi'
import { verdictLabels } from '../labels'
import { ImportanceSelect } from './ImportanceSelect'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface InsightRatingControlsProps {
  insightCode: string
  /** The caller's saved rating of this insight, if any. */
  rating: InsightRating | undefined
  saving: boolean
  onRate: (input: RateInsightInput) => void
}

const verdicts = Object.keys(verdictLabels) as InsightVerdict[]

/** Verdict buttons with an optional comment and importance under one insight. */
export function InsightRatingControls({ insightCode, rating, saving, onRate }: InsightRatingControlsProps) {
  // null = untouched, so the saved value shows through once it arrives.
  const [draft, setDraft] = useState<string | null>(null)
  const comment = draft ?? rating?.comment ?? ''
  useUnsavedWork(draft !== null && draft.trim() !== (rating?.comment ?? ''))
  const save = (verdict: InsightVerdict, importance: number | null) =>
    onRate({ insightCode, verdict, importance, comment: comment.trim() || null })

  return (
    <div className="mt-2 flex flex-col gap-2 border-t border-surface-border pt-2">
      <div className="flex flex-wrap items-center gap-1">
        {verdicts.map((verdict) => (
          <button
            key={verdict}
            type="button"
            aria-pressed={rating?.verdict === verdict}
            disabled={saving}
            onClick={() => save(verdict, rating?.importance ?? null)}
            className={`min-h-9 rounded-lg border px-2 py-1 text-xs ${
              rating?.verdict === verdict
                ? 'border-text bg-text text-surface-page'
                : 'border-control-border text-text-muted hover:text-text'
            }`}
          >
            {verdictLabels[verdict]}
          </button>
        ))}
        {rating?.verdict && (
          <ImportanceSelect
            value={rating.importance}
            onChange={(importance) => save(rating.verdict!, importance)}
          />
        )}
      </div>
      {rating?.verdict && (
        <div className="flex gap-2">
          <input
            aria-label="Komentarz"
            placeholder="Komentarz (opcjonalnie)"
            maxLength={1000}
            value={comment}
            onChange={(event) => setDraft(event.target.value)}
            className="min-h-11 min-w-0 flex-1 rounded-lg border border-control-border bg-surface-raised px-2 py-1 text-base lg:text-sm"
          />
          <button
            type="button"
            disabled={saving || comment.trim() === (rating.comment ?? '')}
            onClick={() => save(rating.verdict!, rating.importance)}
            className="min-h-11 rounded-lg border border-control-border px-3 text-sm disabled:opacity-40"
          >
            Zapisz
          </button>
        </div>
      )}
    </div>
  )
}
