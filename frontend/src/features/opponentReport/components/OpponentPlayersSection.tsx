import { memo } from 'react'
import { Button } from '../../../components/ui/Button'
import { EmptyState } from '../../../components/ui/EmptyState'
import { faceitProfileUrl } from '../../../constants'
import type { OpponentDemoPlayer, OpponentFaceitAccount } from '../../../services/opponentDemoInsightsApi'
import { plural } from '../demoLabels'
import { useFindOpponentOnFaceit } from '../hooks/useOpponentDemoInsights'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'short' })

interface OpponentPlayersSectionProps {
  opponentName: string
  players: OpponentDemoPlayer[]
  faceitConfigured: boolean
  canManage: boolean
}

/** Players seen in the demos with their numbers; coach/manager can look their FACEIT accounts up. */
export const OpponentPlayersSection = memo(function OpponentPlayersSection({
  opponentName,
  players,
  faceitConfigured,
  canManage,
}: OpponentPlayersSectionProps) {
  const lookup = useFindOpponentOnFaceit(opponentName)

  if (players.length === 0) {
    return (
      <EmptyState
        icon="inbox"
        title="Brak graczy z demek"
        description={
          canManage
            ? 'Dodaj demki w zakładce „Demki” — gracze rywala pojawią się tutaj.'
            : 'Poproś trenera o dodanie demek.'
        }
      />
    )
  }

  const results = new Map(lookup.data?.players.map((account) => [account.steamId64, account]))

  return (
    <section className="flex flex-col gap-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-lg font-medium">Gracze z demek</h2>
        {canManage && faceitConfigured && (
          <Button variant="secondary" isLoading={lookup.isPending} onClick={() => lookup.mutate()}>
            Znajdź na FACEIT
          </Button>
        )}
      </div>
      {canManage && !faceitConfigured && (
        <p className="text-sm text-text-muted">Wyszukiwanie wymaga klucza FACEIT na serwerze</p>
      )}
      {lookup.isError && <p className="text-sm text-danger-400">{lookup.error.message}</p>}
      <ul className="grid gap-2 sm:grid-cols-2">
        {players.map((player) => (
          <li
            key={player.steamId64}
            className="flex min-w-0 flex-col gap-1 rounded-xl bg-surface-card px-3 py-2 text-sm"
          >
            <span className="font-medium break-words">{player.name}</span>
            <span className="text-xs text-text-muted">
              {player.rounds} {plural(player.rounds, 'runda', 'rundy', 'rund')} · {player.demos}{' '}
              {plural(player.demos, 'demka', 'demki', 'demek')}
              {player.matchesAgainstUs > 0 && ` (z nami: ${player.matchesAgainstUs})`}
              {player.maps.length > 0 && ` · ${player.maps.join(', ')}`}
            </span>
            <span className="text-xs text-text-muted">
              Fragi {player.kills} · otwarcia {player.openingWins}/{player.openingDuels} · AWP{' '}
              {player.awpKills} · clutche {player.clutchWins}/{player.clutchAttempts}
              {player.lastSeenAtUtc && ` · ostatnio ${dateFormatter.format(new Date(player.lastSeenAtUtc))}`}
            </span>
            <FaceitAccountLine player={player} result={results.get(player.steamId64)} />
          </li>
        ))}
      </ul>
    </section>
  )
})

/** The saved account of a player, or what the last lookup said about them. */
function FaceitAccountLine({
  player,
  result,
}: {
  player: OpponentDemoPlayer
  result: OpponentFaceitAccount | undefined
}) {
  const nickname = player.faceit?.nickname ?? (result?.status === 'Found' ? result.nickname : null)
  const elo = player.faceit?.elo ?? result?.elo

  if (nickname) {
    return (
      <a
        href={faceitProfileUrl(nickname)}
        target="_blank"
        rel="noreferrer"
        className="inline-flex min-h-11 items-center self-start text-xs break-all text-primary-400 hover:underline"
      >
        FACEIT: {nickname}
        {elo ? ` · ${elo} ELO` : ''}
      </a>
    )
  }

  if (!result) return null

  return (
    <span className="text-xs text-warning-300">
      {result.status === 'NotFound' ? 'Brak konta FACEIT' : 'Nie sprawdzono, spróbuj ponownie'}
    </span>
  )
}
