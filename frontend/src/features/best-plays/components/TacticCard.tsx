import { memo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import type { BestPlays, BestTactic } from '../../../services/bestPlaysApi'
import type { EconomyType } from '../../../services/tacticsApi'
import { grenadeTypeLabels } from '../../nades/labels'
import { formatRoundTime } from '../../tactics/components/import/demoImport'
import { economyLabels } from '../../tactics/labels'
import { useSaveBestTactic } from '../hooks/useBestPlays'
import { formatInterval, formatPercent, formatPoints, formatSample, positionLabel } from '../labels'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'
import { EvidenceBadge } from './EvidenceBadge'
import { SaveTacticForm } from './SaveTacticForm'

/** Props of {@link TacticCard}. */
interface TacticCardProps {
  tactic: BestTactic
  plays: Pick<BestPlays, 'mapName' | 'side' | 'source'>
  savedKey: string
  isShown: boolean
  onShow: (id: number) => void
}

/** One recommended tactic: grenades, positions, sample, uncertainty and "save to Playbook". */
export const TacticCard = memo(function TacticCard({
  tactic,
  plays,
  savedKey,
  isShown,
  onShow,
}: TacticCardProps) {
  const [isSaving, setIsSaving] = useState(false)
  const save = useSaveBestTactic(savedKey)
  const savedId = useSavedPlaysStore((state) => state.saved[savedKey])

  function handleSave(name: string, economy: EconomyType) {
    const throwerName = plays.source === 'Pro' ? 'pro' : 'nasza drużyna'
    save.mutate(
      {
        mapName: plays.mapName,
        side: plays.side,
        name,
        economy,
        note: tactic.note,
        addToNadeLibrary: true,
        grenades: tactic.nades.map((nade) => ({
          type: nade.type,
          throwerName,
          throwX: nade.throwX,
          throwY: nade.throwY,
          landX: nade.landX,
          landY: nade.landY,
          secondsIntoRound: nade.second,
          title: nade.title,
          description: nade.description,
        })),
        positions: tactic.positions.map((position) => ({
          x: position.x,
          y: position.y,
          description: positionLabel(position),
        })),
      },
      { onSuccess: () => setIsSaving(false) },
    )
  }

  return (
    <li className="min-w-0">
      <Card className="flex flex-col gap-2">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div className="min-w-0">
            <h3 className="font-medium break-words">{tactic.name}</h3>
            <p className="text-sm text-text-muted">
              {economyLabels[tactic.economy]} · {formatSample(tactic.rounds, tactic.series)}
            </p>
          </div>
          <EvidenceBadge evidence={tactic.evidence} />
        </div>

        <p className="text-sm">
          Wygrane <strong>{formatPercent(tactic.winRate)}</strong> wobec oczekiwanych{' '}
          {formatPercent(tactic.expectedWinRate)}: {formatPoints(tactic.winDifference.value)} p.p. (
          {formatInterval(tactic.winDifference)})
        </p>
        {plays.side === 'T' && (
          <p className="text-sm text-text-muted">
            Podłożenie: {tactic.plantShare === null ? 'brak danych' : formatPercent(tactic.plantShare)} ·
            bombsite: {tactic.mainSite ?? 'brak danych'}
          </p>
        )}

        <ol className="flex flex-col gap-1 text-sm">
          {tactic.nades.map((nade, index) => (
            <li key={index} className="flex gap-2">
              <span className="shrink-0 text-text-muted tabular-nums">{formatRoundTime(nade.second)}</span>
              <span className="min-w-0 break-words">
                {nade.title}
                <span className="sr-only"> ({grenadeTypeLabels[nade.type]})</span>
              </span>
            </li>
          ))}
        </ol>

        {tactic.positions.length > 0 && (
          <div className="text-sm">
            <p className="text-text-muted">Pozycje</p>
            <ol className="list-inside list-decimal">
              {tactic.positions.map((position, index) => (
                <li key={index}>{positionLabel(position)}</li>
              ))}
            </ol>
          </div>
        )}

        {save.error && !isSaving && (
          <p role="alert" className="text-sm text-danger-400">
            {save.error.message}
          </p>
        )}

        <div className="flex flex-wrap items-center gap-2">
          <Button variant="ghost" size="sm" aria-pressed={isShown} onClick={() => onShow(tactic.id)}>
            {isShown ? 'Na radarze' : 'Pokaż na radarze'}
          </Button>
          {savedId ? (
            <Link
              to={`/playbook?${new URLSearchParams({ tab: 'tactics', map: plays.mapName, tactic: savedId })}`}
              className="ml-auto flex min-h-11 items-center text-sm text-primary-400 underline"
            >
              Zapisano — otwórz taktykę
            </Link>
          ) : (
            <Button
              size="sm"
              className="ml-auto"
              aria-haspopup="dialog"
              disabled={save.isPending}
              onClick={() => setIsSaving(true)}
            >
              Zapisz do Playbooka
            </Button>
          )}
        </div>
      </Card>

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
    </li>
  )
})
