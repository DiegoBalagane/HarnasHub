import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import { Icon } from '../../../components/ui/Icon'
import type { SwipeHandlers } from '../../../components/useSwipe'
import type { BestPlays, BestTactic } from '../../../services/bestPlaysApi'
import { mapSideLabels } from '../../map-strategy/labels'
import { RoundReplay } from '../../match-analysis/components/RoundReplay'
import { grenadeTypeLabels } from '../../nades/labels'
import { formatRoundTime } from '../../tactics/components/import/demoImport'
import { TacticPlayback, type PlaybackContent } from '../../tactics/components/playback/TacticPlayback'
import { economyLabels } from '../../tactics/labels'
import { useSaveBestTactic } from '../hooks/useBestPlays'
import {
  expectedSentence,
  formatPercent,
  proMatches,
  rangeSentence,
  RESULT_HEADER_HEIGHT,
  tacticSummary,
} from '../labels'
import { toTacticPayload, type SaveTacticValues } from '../payloads'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'
import { EvidenceBadge } from './EvidenceBadge'
import { SaveTacticForm } from './SaveTacticForm'

/** The numbers behind a tactic, folded away until asked for. */
function TacticDetails({ tactic, side }: { tactic: BestTactic; side: BestPlays['side'] }) {
  const { evidence, rounds, series, wins, expectedWinRate, winDifference, plantShare, mainSite } = tactic
  const throws = tactic.steps.flatMap((step) => step.throws)

  return (
    <details className="text-sm">
      <summary className="flex min-h-11 cursor-pointer items-center text-text-muted">Szczegóły</summary>
      <div className="flex flex-col gap-2">
        {evidence === 'Example' ? (
          <p>Pokazana jest runda {tactic.roundNumber} jednego meczu pro.</p>
        ) : (
          <>
            {wins !== null && expectedWinRate !== null && (
              <p>{expectedSentence(expectedWinRate, wins / rounds)}</p>
            )}
            {winDifference && expectedWinRate !== null && (
              <p className="text-text-muted">{rangeSentence(expectedWinRate, winDifference)}</p>
            )}
            {series !== null && <p>Widziane w {proMatches(series)}.</p>}
          </>
        )}
        {side === 'T' && plantShare !== null && (
          <p>
            Bombę podłożono w {formatPercent(plantShare)} tych rund
            {mainSite && `, najczęściej na ${mainSite}`}.
          </p>
        )}
        {throws.length > 0 && (
          <ul className="flex flex-col gap-1">
            {throws.map((thrown, index) => (
              <li key={index} className="break-words">
                {thrown.second !== null && `${formatRoundTime(thrown.second)} `}
                {grenadeTypeLabels[thrown.type]}
                {thrown.share !== null && ` · powtarza się w ${formatPercent(thrown.share)} takich rund`}
                {thrown.effect && ` · w pokazanej rundzie: ${thrown.effect}`}
              </li>
            ))}
          </ul>
        )}
      </div>
    </details>
  )
}

/** Props of {@link TacticResult}. */
interface TacticResultProps {
  tactic: BestTactic
  plays: Pick<BestPlays, 'mapName' | 'side' | 'roundKind'>
  savedKey: string
  /** Swiping the heading changes the result; inside the player a swipe changes the step. */
  swipe: SwipeHandlers
}

/** One recommended tactic: the whole round played step by step, its numbers and "save to Playbook". */
export function TacticResult({ tactic, plays, savedKey, swipe }: TacticResultProps) {
  const [stepIndex, setStepIndex] = useState(0)
  const [isSaving, setIsSaving] = useState(false)
  const [isReplaying, setIsReplaying] = useState(false)
  const save = useSaveBestTactic(savedKey)
  const savedId = useSavedPlaysStore((state) => state.saved[savedKey])
  const { mapName, side } = plays
  const content = useMemo<PlaybackContent>(
    () => ({ mapName, side, players: tactic.players, steps: tactic.steps }),
    [tactic, mapName, side],
  )

  function handleSave(values: SaveTacticValues) {
    save.mutate(toTacticPayload(plays, tactic, values), { onSuccess: () => setIsSaving(false) })
  }

  return (
    <article className="flex w-full min-w-0 flex-col gap-3">
      <header className="flex flex-col gap-1" {...swipe}>
        <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
          <h2 className="min-w-0 text-lg font-semibold break-words">{tactic.name}</h2>
          <EvidenceBadge evidence={tactic.evidence} />
          <p className="text-sm text-text-muted">
            {mapName} · {mapSideLabels[side]} · {economyLabels[tactic.economy]}
          </p>
        </div>
        <p className="text-sm">{tacticSummary(tactic, plays.roundKind)}</p>
        {!tactic.modelWon && (
          <p className="flex items-start gap-2 text-sm text-warning-300">
            <Icon name="alert" className="mt-0.5 h-4 w-4 shrink-0" />
            <span>
              Pokazana runda była przegrana.
              {tactic.wins === 0 && ' Żadna z takich rund nie została wygrana.'}
            </span>
          </p>
        )}
      </header>

      <TacticPlayback
        content={content}
        stepIndex={stepIndex}
        onStepChange={setStepIndex}
        taken={RESULT_HEADER_HEIGHT}
      >
        <div className="flex flex-wrap items-center gap-2">
          {savedId ? (
            <Link
              to={`/playbook?${new URLSearchParams({ tab: 'tactics', map: mapName, tactic: savedId })}`}
              className="flex min-h-11 items-center text-sm text-primary-400 underline"
            >
              Zapisano — otwórz taktykę
            </Link>
          ) : (
            <Button aria-haspopup="dialog" disabled={save.isPending} onClick={() => setIsSaving(true)}>
              Zapisz do Playbooka
            </Button>
          )}
          <Button variant="secondary" aria-haspopup="dialog" onClick={() => setIsReplaying(true)}>
            Zobacz całą rundę
          </Button>
        </div>

        <TacticDetails tactic={tactic} side={side} />
      </TacticPlayback>

      {isSaving && (
        <Modal title="Zapisz taktykę" onClose={() => setIsSaving(false)}>
          <SaveTacticForm
            tactic={tactic}
            isSaving={save.isPending}
            error={save.error?.message ?? null}
            onSave={handleSave}
          />
        </Modal>
      )}
      {isReplaying && (
        <Modal title="Cała runda z meczu pro" onClose={() => setIsReplaying(false)} extraWide>
          <RoundReplay
            source="ProDemo"
            sourceId={tactic.demoId}
            roundNumber={tactic.roundNumber}
            side={side}
          />
        </Modal>
      )}
    </article>
  )
}
