import { memo } from 'react'
import type { MatchRound, RoundKill, TeamEconomy } from '../../../services/matchAnalysisApi'
import type { RoundTacticMatch } from '../../../services/tacticMatchingApi'
import { buyTypeLabels, buyTypeShort, endReasonLabels, formatRoundTime } from '../labels'
import { Button } from '../../../components/ui/Button'
import { Icon } from '../../../components/ui/Icon'
import { weaponLabel } from '../weaponLabels'

interface RoundRowProps {
  round: MatchRound
  expanded: boolean
  onToggle: (roundNumber: number) => void
  /** Opens the 2D replay of this round. */
  onReplay: (roundNumber: number) => void
  /** The Playbook tactic this round was automatically matched to, if any. */
  tacticMatch?: RoundTacticMatch
}

function BuyBadge({ economy }: { economy: TeamEconomy | null }) {
  if (!economy) {
    return <span className="w-8 text-center text-text-subtle">—</span>
  }

  return (
    <span
      title={`${buyTypeLabels[economy.buyType]} · $${economy.equipmentValue.toLocaleString('pl-PL')}`}
      className="w-8 rounded bg-surface-raised px-1 text-center text-xs font-semibold text-text"
    >
      {buyTypeShort[economy.buyType]}
    </span>
  )
}

function killTags(kill: RoundKill): string {
  const tags = [
    kill.isOpening && 'otwarcie',
    kill.headshot && 'HS',
    kill.wallbang && 'przez ścianę',
    kill.throughSmoke && 'przez smoke',
    kill.noScope && 'noscope',
    kill.attackerBlind && 'oślepiony',
    kill.isTeamKill && 'teamkill',
  ].filter(Boolean)
  return tags.length ? ` (${tags.join(', ')})` : ''
}

/** One round of the timeline: number, result, our side, both buys, end reason, plant site and matched tactic; expands to
 * the kill list with a "replay" button. */
export const RoundRow = memo(function RoundRow({
  round,
  expanded,
  onToggle,
  onReplay,
  tacticMatch,
}: RoundRowProps) {
  const outcome =
    round.weWon === null
      ? { label: '—', className: 'text-text-subtle' }
      : round.weWon
        ? { label: 'Wygrana', className: 'text-success-300' }
        : { label: 'Przegrana', className: 'text-danger-300' }

  return (
    <li
      id={`round-${round.number}`}
      className={`min-w-0 scroll-mb-20 rounded-xl bg-surface-card ${expanded ? 'outline-1 outline-control-border' : ''}`}
    >
      <button
        type="button"
        aria-expanded={expanded}
        onClick={() => onToggle(round.number)}
        className="flex min-h-14 w-full flex-wrap items-center gap-x-3 gap-y-1 rounded-xl px-3 py-2 text-left text-sm hover:bg-surface-raised"
      >
        <span className="w-8 font-mono text-text-muted">R{round.number}</span>
        <span className={`w-20 text-xs font-semibold ${outcome.className}`}>{outcome.label}</span>
        <span className="w-14 font-mono">
          {round.ourScoreAfter}:{round.opponentScoreAfter}
        </span>
        <span className="w-8 text-text-muted">{round.ourSide ?? '?'}</span>
        <span className="flex items-center gap-1">
          <BuyBadge economy={round.ourEconomy} />
          <span className="text-text-subtle">vs</span>
          <BuyBadge economy={round.opponentEconomy} />
        </span>
        <span className="min-w-28 text-text-muted">{endReasonLabels[round.endReason]}</span>
        {round.bomb && (
          <span className="text-warning-400">
            Plant {round.bomb.site ?? '?'} {formatRoundTime(round.bomb.plantSecondsIntoRound)}
            {round.bomb.defused ? ' · rozbrojona' : ''}
          </span>
        )}
        {tacticMatch && (
          <span
            className="text-info-300"
            title="Automatyczne dopasowanie pozycji i granatów z pierwszych sekund rundy"
          >
            Taktyka: {tacticMatch.tacticName} (dopasowanie {tacticMatch.scorePercent}%)
          </span>
        )}
        <span className="ml-auto text-text-subtle">
          <Icon name={expanded ? 'chevronUp' : 'chevronDown'} className="h-4 w-4" />
        </span>
      </button>

      {expanded && (
        <ul className="flex flex-col gap-1 border-t border-surface-border px-3 py-2 text-sm">
          <li>
            <Button variant="secondary" onClick={() => onReplay(round.number)}>
              <Icon name="play" className="inline h-4 w-4 align-text-bottom" /> Odtwórz
            </Button>
          </li>
          {round.kills.length === 0 && <li className="text-text-subtle">Brak zabójstw w tej rundzie.</li>}
          {round.kills.map((kill, index) => (
            <li
              key={index}
              className={`break-words ${
                kill.byUs === null ? 'text-text-muted' : kill.byUs ? 'text-success-300' : 'text-danger-300'
              }`}
            >
              <span className="mr-2 font-mono text-text-subtle">
                {formatRoundTime(kill.secondsIntoRound)}
              </span>
              {kill.byUs !== null && (
                <span className="mr-2 text-xs font-semibold">{kill.byUs ? 'my' : 'rywal'}</span>
              )}
              {kill.killerName
                ? `${kill.killerName} → ${kill.victimName}`
                : `${kill.victimName} — śmierć bez zabójcy`}
              <span className="text-text-subtle">
                {' '}
                [{weaponLabel(kill.weapon)}]{killTags(kill)}
                {kill.victimZone ? ` · ${kill.victimZone}` : ''}
                {kill.assisterName ? ` · asysta: ${kill.assisterName}` : ''}
              </span>
            </li>
          ))}
        </ul>
      )}
    </li>
  )
})
