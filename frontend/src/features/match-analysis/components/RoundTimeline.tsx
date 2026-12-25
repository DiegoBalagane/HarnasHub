import { memo, useCallback, useEffect, useMemo, useState } from 'react'
import type { MatchTimeline } from '../../../services/matchAnalysisApi'
import type { RoundTacticMatch } from '../../../services/tacticMatchingApi'
import { useMatchTacticMatches } from '../../tactics/hooks/useTacticMatching'
import { useRoundKeys } from '../hooks/useRoundKeys'
import { buyTypeLabels, buyTypeShort } from '../labels'
import { RoundReplayModal } from './RoundReplayModal'
import { RoundRow } from './RoundRow'

interface RoundTimelineProps {
  matchResultId: string
  timeline: MatchTimeline
  /** The expanded round (from the URL). */
  selectedRound: number | null
  onSelectRound: (round: number | null) => void
}

/** Round-by-round match timeline: one expandable row per round with result, sides, buys, end reason, plant site and the
 * automatically matched Playbook tactic; an expanded round can be replayed in 2D. */
export const RoundTimeline = memo(function RoundTimeline({
  matchResultId,
  timeline,
  selectedRound,
  onSelectRound,
}: RoundTimelineProps) {
  const [replayRound, setReplayRound] = useState<number | null>(null)
  const { data: tacticMatches } = useMatchTacticMatches(matchResultId)
  const matchesByRound = useMemo(
    () =>
      new Map<number, RoundTacticMatch>(
        (tacticMatches?.rounds ?? []).map((match) => [match.roundNumber, match]),
      ),
    [tacticMatches],
  )
  const toggle = useCallback(
    (roundNumber: number) => onSelectRound(selectedRound === roundNumber ? null : roundNumber),
    [onSelectRound, selectedRound],
  )
  const closeReplay = useCallback(() => {
    setReplayRound(null)
    // The button that opened the replay is gone once another round was watched, so focus moves to that round's row.
    requestAnimationFrame(() => {
      if (document.activeElement !== document.body) return
      document.querySelector<HTMLElement>(`#round-${selectedRound} button`)?.focus()
    })
  }, [selectedRound])
  useRoundKeys({
    enabled: replayRound === null,
    round: selectedRound,
    roundsCount: timeline.rounds.length,
    onSelect: onSelectRound,
    onReplay: setReplayRound,
  })

  // A linked or keyboard-picked round is brought into view.
  useEffect(() => {
    if (selectedRound === null) return
    document.getElementById(`round-${selectedRound}`)?.scrollIntoView?.({ block: 'nearest' })
  }, [selectedRound])

  return (
    <section className="flex flex-col gap-3">
      {!timeline.ourTeamResolved && (
        <p className="rounded-xl bg-warning-500/10 p-3 text-sm text-warning-300">
          Nie rozpoznano naszej drużyny — „my” to drużyna, która zaczęła po stronie T.
        </p>
      )}
      {tacticMatches && !tacticMatches.mapCalibrated && (
        <p className="text-xs text-warning-300">
          Mapa niekalibrowana — pozycje niedostępne: odtwarzanie 2D pokaże tylko zabójstwa, a rundy nie są
          dopasowywane do taktyk.
        </p>
      )}
      {tacticMatches?.mapCalibrated && !tacticMatches.hasPositions && (
        <p className="text-xs text-text-muted">
          Demka przeanalizowana bez pozycji graczy — podmień ją, aby odtwarzać rundy 2D i dopasowywać taktyki
          po pozycjach.
        </p>
      )}
      <p className="text-xs text-text-subtle">
        Kupno (my vs rywal):{' '}
        {(Object.keys(buyTypeShort) as (keyof typeof buyTypeShort)[])
          .map((buyType) => `${buyTypeShort[buyType]} = ${buyTypeLabels[buyType]}`)
          .join(' · ')}
      </p>
      <ul className="flex flex-col gap-1">
        {timeline.rounds.map((round) => (
          <RoundRow
            key={round.number}
            round={round}
            expanded={selectedRound === round.number}
            onToggle={toggle}
            onReplay={setReplayRound}
            tacticMatch={matchesByRound.get(round.number)}
          />
        ))}
      </ul>
      {replayRound !== null && (
        <RoundReplayModal
          source="Match"
          sourceId={matchResultId}
          initialRound={replayRound}
          onClose={closeReplay}
          onRoundChange={onSelectRound}
        />
      )}
    </section>
  )
})
