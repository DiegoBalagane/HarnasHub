import { memo, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Icon } from '../../../components/ui/Icon'
import type { ClutchSummary } from '../../../services/matchAnalysisApi'
import { RoundReplayModal } from './RoundReplayModal'

interface ClutchSectionProps {
  matchResultId: string
  clutches: ClutchSummary
}

/** Our clutches: attempts and wins per player, then only the won ones, each opening its round in the 2D replay. */
export const ClutchSection = memo(function ClutchSection({ matchResultId, clutches }: ClutchSectionProps) {
  const [replayRound, setReplayRound] = useState<number | null>(null)

  if (clutches.players.length === 0) {
    return null
  }

  const players = [...clutches.players].sort(
    (a, b) => b.won - a.won || b.attempts - a.attempts || a.name.localeCompare(b.name),
  )
  const won = clutches.clutches
    .filter((clutch) => clutch.isOurs && clutch.won)
    .sort((a, b) => a.roundNumber - b.roundNumber)

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Clutche</h2>
      <div className="max-w-md rounded-xl bg-surface-card px-3 py-1">
        <table className="w-full table-fixed text-sm">
          <thead className="text-xs text-text-subtle">
            <tr>
              <th scope="col" className="py-2 text-left font-normal">
                Gracz
              </th>
              <th scope="col" className="w-16 py-2 text-right font-normal">
                Próby
              </th>
              <th scope="col" className="w-20 py-2 text-right font-normal">
                Wygrane
              </th>
            </tr>
          </thead>
          <tbody>
            {players.map((player) => (
              <tr key={player.steamId64} className="border-t border-surface-border">
                <th scope="row" className="truncate py-2 text-left font-normal" title={player.name}>
                  {player.name}
                </th>
                <td className="py-2 text-right font-mono">{player.attempts}</td>
                <td className="py-2 text-right font-mono">{player.won}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {won.length === 0 ? (
        <p className="text-sm text-text-muted">Żadnego wygranego clutcha.</p>
      ) : (
        <>
          <h3 className="text-sm font-semibold text-text-muted">Wygrane clutche</h3>
          <ul aria-label="Wygrane clutche" className="flex flex-col gap-1 text-sm">
            {won.map((clutch) => (
              <li
                key={`${clutch.roundNumber}-${clutch.steamId64}`}
                className="flex min-w-0 items-center gap-3"
              >
                <Button
                  variant="secondary"
                  aria-label={`Odtwórz rundę ${clutch.roundNumber}`}
                  onClick={() => setReplayRound(clutch.roundNumber)}
                >
                  <Icon name="play" className="inline h-4 w-4 align-text-bottom" /> R{clutch.roundNumber}
                </Button>
                <span className="min-w-0 break-words">
                  {clutch.name} · 1v{clutch.versus}
                </span>
              </li>
            ))}
          </ul>
        </>
      )}
      {replayRound !== null && (
        <RoundReplayModal
          source="Match"
          sourceId={matchResultId}
          initialRound={replayRound}
          onClose={() => setReplayRound(null)}
        />
      )}
    </section>
  )
})
