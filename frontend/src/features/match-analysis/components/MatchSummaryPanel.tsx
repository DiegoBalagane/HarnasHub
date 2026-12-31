import { memo, useCallback, useState } from 'react'
import { SectionLoading } from '../../../components/ui/SectionStates'
import type { SummaryInsight } from '../../../services/matchSummaryApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useInsightRatings } from '../hooks/useInsightRatings'
import { useMatchTimeline } from '../hooks/useMatchAnalysis'
import { useMatchSummary } from '../hooks/useMatchSummary'
import { LoadError } from './LoadError'
import { PracticeList } from './PracticeList'
import { ProOtherSections } from './ProOtherSections'
import { ProStatusNote } from './ProStatusNote'
import { RoundReplayModal } from './RoundReplayModal'
import { SummaryInsightCard } from './SummaryInsightCard'

/** Coach/Manager summary of the match: overview, what to practise, and what went badly and well, ranked by earlier ratings. */
export const MatchSummaryPanel = memo(function MatchSummaryPanel({
  matchResultId,
}: {
  matchResultId: string
}) {
  const allowed = useIsCoachOrManager()
  const query = useMatchSummary(matchResultId, allowed)
  const { query: ratings, rate } = useInsightRatings(matchResultId, allowed)
  const [replay, setReplay] = useState<{ round: number; label: string } | null>(null)
  const mapName = useMatchTimeline(matchResultId, allowed).data?.mapName
  const openRound = useCallback((round: number, label: string) => setReplay({ round, label }), [])
  const summary = query.data

  if (!allowed) {
    return null
  }

  const noPro = summary?.proStatus?.status === 'None'

  const renderList = (title: string, insights: SummaryInsight[]) => (
    <section className="flex min-w-0 flex-col gap-2">
      <h3 className="font-medium">{title}</h3>
      {insights.length === 0 ? (
        <p className="text-sm text-text-muted">
          {noPro ? 'Bez demek pro nie oceniamy.' : 'Nic się tu nie wyróżniło w tym meczu.'}
        </p>
      ) : (
        <ul className="flex flex-col gap-2">
          {insights.map((insight) => (
            <SummaryInsightCard
              key={insight.code}
              insight={insight}
              mapName={mapName}
              rating={ratings.data?.find((r) => r.isMine && r.insightCode === insight.code)}
              canRate={ratings.isSuccess}
              saving={rate.isPending}
              onRate={rate.mutate}
              onOpenRound={openRound}
            />
          ))}
        </ul>
      )}
    </section>
  )

  const renderSummary = () => {
    if (!summary) {
      return null
    }

    if (summary.status === 'TeamUnknown') {
      return (
        <p className="text-sm text-text-muted">
          Nie rozpoznano naszej drużyny — poproś graczy o połączenie konta Steam w ustawieniach.
        </p>
      )
    }

    if (!summary.overview) {
      return <p className="text-sm text-text-muted">Za mało danych w demce na podsumowanie.</p>
    }

    return (
      <>
        <p>{summary.overview}</p>
        <ProStatusNote
          status={summary.proStatus}
          mapName={mapName}
          scope="match"
          hasVerdict={summary.wentBadly.length + summary.wentWell.length > 0}
        />
        <section className="flex flex-col gap-2">
          <h3 className="font-medium">Do przećwiczenia</h3>
          <PracticeList
            items={summary.practice}
            insights={summary.wentBadly}
            emptyText={noPro ? 'Bez porównania z pro nie proponujemy ćwiczeń.' : undefined}
            onOpenRound={openRound}
          />
        </section>
        {ratings.error && (
          <LoadError
            message={`Nie udało się wczytać ocen: ${ratings.error.message}`}
            onRetry={() => ratings.refetch()}
          />
        )}
        {/* Without pro demos both lists would only repeat that nothing is judged. */}
        {!(noPro && summary.wentBadly.length + summary.wentWell.length === 0) && (
          <div className="grid min-w-0 items-start gap-3 md:grid-cols-2">
            {renderList('Co poszło źle', summary.wentBadly)}
            {renderList('Co poszło dobrze', summary.wentWell)}
          </div>
        )}
        <ProOtherSections comparisons={summary.comparisons ?? []} mapName={mapName} />
        {rate.error && (
          <p role="alert" className="text-sm text-danger-400">
            {rate.error.message}
          </p>
        )}
      </>
    )
  }

  return (
    <section className="flex min-w-0 flex-col gap-3">
      <h2 className="text-lg font-semibold">Podsumowanie meczu</h2>
      {query.isLoading && <SectionLoading label="Ładowanie podsumowania…" compact />}
      {query.error && (
        <LoadError
          message={`Nie udało się wczytać podsumowania: ${query.error.message}`}
          onRetry={() => query.refetch()}
        />
      )}
      {renderSummary()}
      {replay && (
        <RoundReplayModal
          source="Match"
          sourceId={matchResultId}
          initialRound={replay.round}
          label={replay.label}
          onClose={() => setReplay(null)}
        />
      )}
    </section>
  )
})
