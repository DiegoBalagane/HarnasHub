import { memo } from 'react'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { insightToneLabels, insightToneStyles } from '../labels'
import { useCoachNotes, useInsightRatings } from '../hooks/useInsightRatings'
import { isMissingTimeline, useMatchInsights } from '../hooks/useMatchAnalysis'
import { InsightRatingControls } from './InsightRatingControls'
import { MissedInsightsSection } from './MissedInsightsSection'
import { SmallSampleNote } from './SmallSampleNote'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'

interface MatchInsightsPanelProps {
  matchResultId: string
}

/** Automatic insights from the match timeline ("0/4 force buyów", lost openings per zone…), problems first; Coach/Manager can rate each one and add missed ones. */
export const MatchInsightsPanel = memo(function MatchInsightsPanel({
  matchResultId,
}: MatchInsightsPanelProps) {
  const { data: insights, isLoading, error } = useMatchInsights(matchResultId)
  const canRate = useIsCoachOrManager()
  const { query, rate, addMissed, remove, share } = useInsightRatings(matchResultId, canRate)
  const coachNotes = useCoachNotes(matchResultId, !canRate).data ?? []
  const ratings = query.data ?? []
  const ratingError = query.error ?? rate.error ?? addMissed.error ?? remove.error ?? share.error

  if (isLoading) {
    return <SectionLoading label="Ładowanie wniosków…" compact />
  }

  if (isMissingTimeline(error)) {
    return null
  }

  if (error) {
    return <SectionError message={error.message} compact />
  }

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Wnioski z demki</h2>
      {!insights?.length && (
        <p className="text-sm text-text-muted">Za mało danych w demce, by wyciągnąć wnioski.</p>
      )}
      <ul className="flex flex-col gap-2">
        {insights?.map((insight) => (
          <li
            key={insight.code}
            className={`min-w-0 rounded-xl border p-3 break-words ${insightToneStyles[insight.tone]}`}
          >
            {insightToneLabels[insight.tone] && (
              <p className="text-xs font-semibold text-text-muted">{insightToneLabels[insight.tone]}</p>
            )}
            <p className="font-medium">{insight.title}</p>
            {insight.isSmallSample && <SmallSampleNote />}
            <p className="mt-1 text-sm text-text-muted">{insight.detail}</p>
            {canRate && query.isSuccess && insight.code !== 'team-unknown' && (
              <InsightRatingControls
                insightCode={insight.code}
                rating={ratings.find((r) => r.isMine && r.insightCode === insight.code)}
                saving={rate.isPending}
                onRate={rate.mutate}
              />
            )}
          </li>
        ))}
      </ul>
      {ratingError && <p className="text-sm text-danger-400">{ratingError.message}</p>}
      {canRate && query.isSuccess && (
        <MissedInsightsSection
          findings={ratings.filter((r) => r.insightCode === null)}
          addMissed={addMissed}
          remove={remove}
          share={share}
        />
      )}
      {!canRate && coachNotes.length > 0 && (
        <div className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-3">
          <h3 className="text-sm font-medium">Uwagi trenera</h3>
          <ul className="flex flex-col gap-1 text-sm break-words">
            {coachNotes.map((note) => (
              <li key={note.id}>{note.text}</li>
            ))}
          </ul>
        </div>
      )}
    </section>
  )
})
