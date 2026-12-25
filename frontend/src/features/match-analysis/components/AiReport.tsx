import { memo, useState } from 'react'
import type { AiFinding, AiInsightReport, AiPlayer } from '../../../services/aiInsightsApi'
import { useAiTrends } from '../hooks/useAiInsights'
import { useInsightRatings } from '../hooks/useInsightRatings'
import { AiFindingCard } from './AiFindingCard'
import { AiPlayerTrend } from './AiPlayerTrend'
import { LoadError } from './LoadError'
import { RoundReplayModal } from './RoundReplayModal'
import { SectionLoading } from '../../../components/ui/SectionStates'

const sections: readonly { type: AiFinding['type']; title: string }[] = [
  { type: 'improve', title: 'Do poprawy' },
  { type: 'keep', title: 'Do zachowania' },
]

/** The ready report: per player "to improve" and "to keep" findings with ratings and replay links, then the trend. */
export const AiReport = memo(function AiReport({
  matchResultId,
  report,
}: {
  matchResultId: string
  report: AiInsightReport
}) {
  const { query: ratings, rate } = useInsightRatings(matchResultId, true)
  const trends = useAiTrends(matchResultId, true)
  const [replay, setReplay] = useState<{ round: number; player: string } | null>(null)

  const renderPlayer = ({ steamId64, playerName }: AiPlayer) => (
    <article
      key={steamId64}
      aria-label={playerName}
      className="flex flex-col gap-3 border-t border-surface-border pt-3"
    >
      <h3 className="font-medium break-words">{playerName}</h3>
      <div className="grid gap-3 md:grid-cols-2">
        {sections.map(({ type, title }) => {
          const findings = report.findings.filter((f) => f.steamId64 === steamId64 && f.type === type)
          return (
            <section key={type} className="flex min-w-0 flex-col gap-2">
              <h4 className="text-sm font-medium">{title}</h4>
              {findings.length === 0 ? (
                <p className="text-xs text-text-subtle">Za mało danych, by coś tu wskazać.</p>
              ) : (
                <ul className="flex flex-col gap-2">
                  {findings.map((finding) => (
                    <AiFindingCard
                      key={finding.key}
                      finding={finding}
                      rating={ratings.data?.find((r) => r.isMine && r.insightCode === finding.key)}
                      canRate={ratings.isSuccess}
                      saving={rate.isPending}
                      onRate={rate.mutate}
                      onOpenRound={(round) => setReplay({ round, player: playerName })}
                    />
                  ))}
                </ul>
              )}
            </section>
          )
        })}
      </div>
      {trends.isLoading && <SectionLoading label="Ładowanie trendu…" compact />}
      {trends.data && <AiPlayerTrend trend={trends.data.players.find((t) => t.steamId64 === steamId64)} />}
    </article>
  )

  return (
    <>
      {report.findings.length === 0 && (
        <p className="text-sm text-text-muted">
          Za mało danych — model nie podał wniosków popartych danymi z meczu.
        </p>
      )}
      {ratings.error && (
        <LoadError
          message={`Nie udało się wczytać ocen: ${ratings.error.message}`}
          onRetry={() => ratings.refetch()}
        />
      )}
      {trends.error && (
        <LoadError
          message={`Nie udało się wczytać trendu: ${trends.error.message}`}
          onRetry={() => trends.refetch()}
        />
      )}
      {rate.error && <p className="text-sm text-danger-400">{rate.error.message}</p>}
      {report.players.map(renderPlayer)}
      <p className="text-xs text-text-subtle">
        Tekst napisał model — sprawdź go przed przekazaniem graczowi.
        {report.rejectedCount > 0 && ` Odrzucone jako niepoparte danymi: ${report.rejectedCount}.`}
      </p>
      {replay && (
        <RoundReplayModal
          source="Match"
          sourceId={matchResultId}
          initialRound={replay.round}
          label={replay.player}
          onClose={() => setReplay(null)}
        />
      )}
    </>
  )
})
