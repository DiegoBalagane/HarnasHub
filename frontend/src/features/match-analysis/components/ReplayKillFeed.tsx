import { memo } from 'react'
import type { ReplayPlayer, RoundReplay } from '../../../services/replayApi'
import { sideColors } from '../replay/drawReplay'
import { formatRoundTime } from '../labels'
import { weaponLabel } from '../weaponLabels'

interface ReplayKillFeedProps {
  replay: RoundReplay
  second: number
  onSeek: (second: number) => void
}

function PlayerName({ player }: { player: ReplayPlayer | undefined }) {
  if (!player) return null
  return (
    <span style={{ color: sideColors[player.side] }}>
      {player.name} ({player.side})
    </span>
  )
}

/** Kills of the round so far; clicking one jumps the replay just before it. */
export const ReplayKillFeed = memo(function ReplayKillFeed({ replay, second, onSeek }: ReplayKillFeedProps) {
  if (replay.kills.length === 0) {
    return <p className="text-sm text-text-subtle">Brak zabójstw w tej rundzie.</p>
  }

  // Upcoming kills stay hidden, so the list never gives away how the round goes.
  const past = replay.kills.filter((kill) => kill.second < second + 1)
  if (past.length === 0) {
    return <p className="text-sm text-text-subtle">Jeszcze nikt nie zginął.</p>
  }

  return (
    <ul className="flex max-h-72 flex-col gap-1 overflow-y-auto text-sm">
      {past.map((kill, index) => (
        <li key={index}>
          <button
            type="button"
            onClick={() => onSeek(Math.max(0, Math.floor(kill.second) - 2))}
            className="min-h-9 w-full break-words text-left transition hover:text-white"
          >
            <span className="mr-2 font-mono text-text-subtle">{formatRoundTime(kill.second)}</span>
            {kill.killer !== null && (
              <>
                <PlayerName player={replay.players[kill.killer]} />
                <span className="text-text-subtle"> → </span>
              </>
            )}
            <PlayerName player={replay.players[kill.victim]} />
            {kill.killer === null && <span className="text-text-subtle"> — śmierć bez zabójcy</span>}
            <span className="text-text-subtle">
              {' '}
              [{weaponLabel(kill.weapon)}
              {kill.headshot ? ', HS' : ''}
              {kill.isTeamKill ? ', teamkill' : ''}]
            </span>
          </button>
        </li>
      ))}
    </ul>
  )
})
