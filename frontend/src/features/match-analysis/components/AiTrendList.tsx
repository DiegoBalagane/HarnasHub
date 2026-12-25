import { memo } from 'react'
import type { AiPlayer } from '../../../services/aiInsightsApi'
import { useAiTrends } from '../hooks/useAiInsights'
import { AiPlayerTrend } from './AiPlayerTrend'
import { LoadError } from './LoadError'
import { SectionLoading } from '../../../components/ui/SectionStates'

/** Every player's trend on its own, shown while there is no AI report to attach the trends to. */
export const AiTrendList = memo(function AiTrendList({
  matchResultId,
  players,
}: {
  matchResultId: string
  players: AiPlayer[]
}) {
  const trends = useAiTrends(matchResultId, true)

  if (trends.isLoading) {
    return <SectionLoading label="Ładowanie trendu…" compact />
  }

  if (trends.error) {
    return (
      <LoadError
        message={`Nie udało się wczytać trendu: ${trends.error.message}`}
        onRetry={() => trends.refetch()}
      />
    )
  }

  return (
    <>
      {players.map(({ steamId64, playerName }) => (
        <article
          key={steamId64}
          aria-label={playerName}
          className="flex flex-col gap-2 border-t border-surface-border pt-3"
        >
          <h3 className="font-medium break-words">{playerName}</h3>
          <AiPlayerTrend trend={trends.data?.players.find((t) => t.steamId64 === steamId64)} />
        </article>
      ))}
    </>
  )
})
