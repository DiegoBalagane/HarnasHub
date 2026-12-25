import { memo, useMemo } from 'react'
import { useMatchDeepAnalysis } from '../hooks/useMatchAnalysis'
import { ExcludePlayerButton } from './ExcludePlayerButton'

interface MatchPlayerAnalysisProps {
  matchResultId: string
}

interface PlayerRow {
  steamId64: string
  name: string
  tradeKills: number
  tradedDeaths: number
  deaths: number
  clutchWon: number
  clutchAttempts: number
  openingWon: number
  openingLost: number
  enemiesFlashed: number
  avgBlind: number
  teamFlashes: number
}

function emptyRow(steamId64: string, name: string): PlayerRow {
  return {
    steamId64,
    name,
    tradeKills: 0,
    tradedDeaths: 0,
    deaths: 0,
    clutchWon: 0,
    clutchAttempts: 0,
    openingWon: 0,
    openingLost: 0,
    enemiesFlashed: 0,
    avgBlind: 0,
    teamFlashes: 0,
  }
}

function Value({ label, value, warn }: { label: string; value: number | string; warn?: boolean }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-text-subtle">{label}</dt>
      <dd className={warn ? 'text-danger-400' : 'text-text'}>{value}</dd>
    </div>
  )
}

/** Per-player cards from the match analysis: trades, clutches, opening duels and flashes of our players. */
export const MatchPlayerAnalysis = memo(function MatchPlayerAnalysis({
  matchResultId,
}: MatchPlayerAnalysisProps) {
  const { data: analysis } = useMatchDeepAnalysis(matchResultId)

  const rows = useMemo(() => {
    if (!analysis) return []
    const map = new Map<string, PlayerRow>()
    const row = (steamId64: string, name: string) => {
      const existing = map.get(steamId64)
      if (existing) return existing
      const created = emptyRow(steamId64, name)
      map.set(steamId64, created)
      return created
    }

    analysis.trades.players.forEach((p) =>
      Object.assign(row(p.steamId64, p.name), {
        tradeKills: p.tradeKills,
        tradedDeaths: p.tradedDeaths,
        deaths: p.deaths,
      }),
    )
    analysis.clutches.players.forEach((p) =>
      Object.assign(row(p.steamId64, p.name), { clutchWon: p.won, clutchAttempts: p.attempts }),
    )
    analysis.openings.players.forEach((p) =>
      Object.assign(row(p.steamId64, p.name), { openingWon: p.won, openingLost: p.lost }),
    )
    analysis.flashes.players.forEach((p) =>
      Object.assign(row(p.steamId64, p.name), {
        enemiesFlashed: p.enemiesFlashed,
        avgBlind: p.avgEnemyBlindSeconds,
        teamFlashes: p.teamFlashes,
      }),
    )
    return [...map.values()].sort((a, b) => a.name.localeCompare(b.name))
  }, [analysis])

  if (!analysis || rows.length === 0) {
    return null
  }

  const hasFlashes = analysis.flashes.hasData

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Analiza graczy z demki</h2>
      <ul className="grid gap-2 sm:grid-cols-2">
        {rows.map((player) => (
          <li key={player.steamId64} className="min-w-0 rounded-xl bg-surface-card p-3">
            <div className="flex items-center justify-between gap-2">
              <h3 className="min-w-0 truncate font-medium" title={player.name}>
                {player.name}
              </h3>
              <ExcludePlayerButton
                matchResultId={matchResultId}
                steamId64={player.steamId64}
                name={player.name}
              />
            </div>
            <dl className="mt-2 grid grid-cols-2 gap-x-3 gap-y-1 text-sm">
              <Value label="Pomszczenia" value={player.tradeKills} />
              <Value label="Zgony pomszczone" value={`${player.tradedDeaths}/${player.deaths}`} />
              <Value label="Clutche" value={`${player.clutchWon}/${player.clutchAttempts}`} />
              <Value label="Otwarcia" value={`${player.openingWon}–${player.openingLost}`} />
              <Value label="Oślepieni wrogowie" value={hasFlashes ? player.enemiesFlashed : '—'} />
              <Value
                label="Śr. oślepienie"
                value={hasFlashes && player.enemiesFlashed > 0 ? `${player.avgBlind.toFixed(1)} s` : '—'}
              />
              <Value
                label="Team flashe"
                value={hasFlashes ? `${player.teamFlashes}${player.teamFlashes > 2 ? ' — dużo' : ''}` : '—'}
                warn={player.teamFlashes > 2}
              />
            </dl>
          </li>
        ))}
      </ul>
    </section>
  )
})
