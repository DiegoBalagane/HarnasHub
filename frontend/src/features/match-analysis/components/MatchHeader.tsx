import { memo, useMemo } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { IconButton } from '../../../components/ui/IconButton'
import { Menu, type MenuItem } from '../../../components/ui/Menu'
import { RoundStrip, ScoreBar, type RoundMark } from '../../../components/ui/RoundStrip'
import type { MatchResult } from '../../../services/resultsApi'
import { opponentProfilePath } from '../../opponents/paths'
import { matchCategoryLabels } from '../../results/labels'
import { scoreOutcomeLabel, scoreToneClass } from '../../results/scoreTone'
import { useMatchTimeline } from '../hooks/useMatchAnalysis'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'long', timeStyle: 'short' })

interface MatchHeaderProps {
  result: MatchResult
  /** Neighbouring matches by date; undefined at either end of the list. */
  olderId?: string
  newerId?: string
  canManage: boolean
  onEdit: () => void
  selectedRound: number | null
  onSelectRound: (round: number) => void
}

/** Top of the match page: back and previous/next match, the score and the clickable round strip. */
export const MatchHeader = memo(function MatchHeader({
  result,
  olderId,
  newerId,
  canManage,
  onEdit,
  selectedRound,
  onSelectRound,
}: MatchHeaderProps) {
  const navigate = useNavigate()
  const { data: timeline } = useMatchTimeline(result.id)
  const rounds = useMemo<RoundMark[]>(
    () =>
      (timeline?.rounds ?? []).flatMap((round) =>
        round.ourSide && round.weWon !== null
          ? [{ number: round.number, side: round.ourSide, won: round.weWon }]
          : [],
      ),
    [timeline],
  )

  const items: MenuItem[] = [
    { label: 'Profil przeciwnika', icon: 'opponents', to: opponentProfilePath(result.opponent) },
  ]
  if (canManage) items.push({ label: 'Edytuj wynik', icon: 'edit', onSelect: onEdit })

  return (
    <header className="flex min-w-0 flex-col gap-3">
      <div className="flex items-center justify-between gap-2">
        <Link
          to="/results"
          className="inline-flex min-h-11 items-center text-sm text-text-muted hover:text-text"
        >
          ← Wyniki
        </Link>
        <div className="flex items-center gap-1">
          <IconButton
            icon="chevronLeft"
            label="Poprzedni mecz"
            disabled={!olderId}
            onClick={() => navigate(`/results/${olderId}`)}
          />
          <IconButton
            icon="chevronRight"
            label="Następny mecz"
            disabled={!newerId}
            onClick={() => navigate(`/results/${newerId}`)}
          />
          <Menu label="Akcje meczu" items={items} />
        </div>
      </div>

      <div className="flex min-w-0 flex-col items-center gap-1 text-center">
        <h1 className="flex w-full min-w-0 flex-wrap items-baseline justify-center gap-x-4">
          <span className="min-w-0 text-lg font-semibold break-words text-text-muted">HarnasHub</span>
          <span
            className={`score text-5xl font-bold whitespace-nowrap lg:text-7xl ${scoreToneClass(result.ourScore, result.opponentScore)}`}
          >
            {result.ourScore}:{result.opponentScore}
          </span>
          <span className="line-clamp-2 min-w-0 text-lg font-semibold break-words" title={result.opponent}>
            {result.opponent}
          </span>
        </h1>
        <p className={`text-sm font-semibold ${scoreToneClass(result.ourScore, result.opponentScore)}`}>
          {scoreOutcomeLabel(result.ourScore, result.opponentScore)}
        </p>
        <p className="text-sm break-words text-text-muted">
          {[
            result.mapName,
            dateFormatter.format(new Date(result.playedAtUtc)),
            matchCategoryLabels[result.category],
            result.tournamentName,
            result.leagueName,
          ]
            .filter(Boolean)
            .join(' · ')}
        </p>
      </div>

      {rounds.length > 0 ? (
        <RoundStrip
          rounds={rounds}
          size="lg"
          selected={selectedRound ?? undefined}
          onSelect={onSelectRound}
        />
      ) : (
        <ScoreBar us={result.ourScore} them={result.opponentScore} />
      )}
    </header>
  )
})
