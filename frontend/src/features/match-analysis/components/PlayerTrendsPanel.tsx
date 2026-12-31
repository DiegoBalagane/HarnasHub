import { memo } from 'react'
import { SectionLoading } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { usePlayerTrends } from '../hooks/usePlayerTrends'
import { LoadError } from './LoadError'
import { PlayerTrendDetails } from './PlayerTrendDetails'

/** Coach/Manager section: the trend of each of our players in the match. */
export const PlayerTrendsPanel = memo(function PlayerTrendsPanel({
  matchResultId,
}: {
  matchResultId: string
}) {
  const allowed = useIsCoachOrManager()
  const { data, isLoading, error, refetch } = usePlayerTrends(matchResultId, allowed)

  if (!allowed || data?.players.length === 0) {
    return null
  }

  const withTrend = data?.players.filter((player) => player.metrics.length > 0) ?? []
  const withoutTrend = data?.players.filter((player) => player.metrics.length === 0) ?? []

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Trendy graczy</h2>
      {isLoading && <SectionLoading label="Ładowanie trendu…" compact />}
      {error && (
        <LoadError message={`Nie udało się wczytać trendu: ${error.message}`} onRetry={() => refetch()} />
      )}
      {withTrend.map((player) => (
        <article
          key={player.steamId64}
          aria-label={player.playerName}
          className="flex flex-col gap-2 border-t border-surface-border pt-3"
        >
          <h3 className="font-medium break-words">{player.playerName}</h3>
          <PlayerTrendDetails trend={player} />
        </article>
      ))}
      {withoutTrend.length > 0 && (
        <p className="text-sm break-words text-text-muted">
          Za mało danych na trend dla: {withoutTrend.map((player) => player.playerName).join(', ')}. Trend
          pojawi się po kolejnych meczach z demką.
        </p>
      )}
    </section>
  )
})
