import { memo } from 'react'
import { Link } from 'react-router-dom'
import type { OpponentProfile } from '../../../services/opponentsApi'
import { RecordBadge } from '../../opponents/components/RecordBadge'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

/** Our history with them: the record per map and every match, each linking to its page. */
export const HeadToHeadMaps = memo(function HeadToHeadMaps({
  profile,
}: {
  profile: Pick<OpponentProfile, 'maps' | 'matches'>
}) {
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-medium">Nasze mecze z nimi</h2>
      {profile.matches.length === 0 && (
        <p className="text-sm text-text-subtle">Jeszcze z nimi nie graliście.</p>
      )}
      {profile.maps.length > 0 && (
        <ul className="grid gap-2 sm:grid-cols-2">
          {profile.maps.map((map) => (
            <li
              key={map.mapName}
              className="flex items-center justify-between gap-2 rounded-xl bg-surface-card px-3 py-2"
            >
              <span className="text-sm">{map.mapName}</span>
              <RecordBadge wins={map.wins} losses={map.losses} draws={map.draws} />
            </li>
          ))}
        </ul>
      )}
      <ul className="flex flex-col gap-1">
        {profile.matches.map((match) => (
          <li key={match.matchResultId}>
            <Link
              to={`/results/${match.matchResultId}`}
              className="flex min-h-11 flex-wrap items-center gap-2 rounded-xl bg-surface-card px-3 py-2 text-sm hover:underline"
            >
              <span>{match.mapName ?? 'bez mapy'}</span>
              <span className="score font-medium tabular-nums">
                {match.ourScore}:{match.opponentScore}
              </span>
              <span className="text-text-subtle">{dateFormatter.format(new Date(match.playedAtUtc))}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  )
})
