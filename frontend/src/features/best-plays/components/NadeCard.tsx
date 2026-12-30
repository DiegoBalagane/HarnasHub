import { memo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import type { BestNade, BestPlays } from '../../../services/bestPlaysApi'
import type { NadeEntry } from '../../../services/nadesApi'
import { grenadeTypeLabels } from '../../nades/labels'
import { formatMovement, setposCommand } from '../../nades/lineup'
import { formatRoundTime } from '../../tactics/components/import/demoImport'
import { useSaveBestNade } from '../hooks/useBestPlays'
import { formatInterval, formatPercent, formatPerThrow, formatPoints, formatSample } from '../labels'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'
import { EvidenceBadge } from './EvidenceBadge'

/** Props of {@link NadeCard}. */
interface NadeCardProps {
  nade: BestNade
  plays: Pick<BestPlays, 'mapName' | 'side'>
  savedKey: string
  /** Library entries of the map, to link the entry this grenade already has. */
  library: NadeEntry[] | undefined
  isShown: boolean
  onShow: (id: number) => void
}

/** One recommended grenade with its sample, uncertainty, details and "save to library". */
export const NadeCard = memo(function NadeCard({
  nade,
  plays,
  savedKey,
  library,
  isShown,
  onShow,
}: NadeCardProps) {
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'failed'>('idle')
  const save = useSaveBestNade(savedKey)
  const entryId = useSavedPlaysStore((state) => state.saved[savedKey]) ?? nade.existingNadeId
  const entry = library?.find((candidate) => candidate.id === entryId)
  // A loaded library without the entry means it was deleted since, so it can be saved again.
  const isInLibrary = entryId !== null && (library === undefined || entry !== undefined)
  const libraryParams = new URLSearchParams({ tab: 'nades', map: plays.mapName })
  if (entry) libraryParams.set('q', entry.title)

  async function handleCopy(command: string) {
    try {
      await navigator.clipboard.writeText(command)
      setCopyState('copied')
    } catch {
      setCopyState('failed')
    }
  }

  function handleSave() {
    save.mutate({
      mapName: plays.mapName,
      side: plays.side,
      type: nade.type,
      title: nade.title,
      description: nade.description,
      landingX: nade.landX,
      landingY: nade.landY,
      throwX: nade.throwX,
      throwY: nade.throwY,
    })
  }

  return (
    <li className="min-w-0">
      <Card className="flex flex-col gap-2">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div className="min-w-0">
            <h3 className="font-medium break-words">{nade.title}</h3>
            <p className="text-sm text-text-muted">
              {grenadeTypeLabels[nade.type]} · typowo w {formatRoundTime(nade.medianSecond)} ·{' '}
              {formatSample(nade.rounds, nade.series)}
            </p>
          </div>
          <EvidenceBadge evidence={nade.evidence} />
        </div>

        <p className="text-sm">
          <strong>{formatPoints(nade.chanceChange.value)} p.p. szansy</strong> względem przeciętnego rzutu (
          {formatInterval(nade.chanceChange)})
        </p>

        <details className="text-sm">
          <summary className="flex min-h-11 cursor-pointer items-center text-text-muted">Szczegóły</summary>
          <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1">
            <dt className="text-text-muted">Wygrane rundy</dt>
            <dd>
              {formatPercent(nade.winRate)} (oczekiwane {formatPercent(nade.expectedWinRate)})
            </dd>
            <dt className="text-text-muted">Oślepieni rywale</dt>
            <dd>{formatPerThrow(nade.enemiesBlinded)}</dd>
            <dt className="text-text-muted">Oślepieni swoi</dt>
            <dd>{formatPerThrow(nade.teammatesBlinded)}</dd>
            <dt className="text-text-muted">Obrażenia</dt>
            <dd>{formatPerThrow(nade.damage)}</dd>
            <dt className="text-text-muted">Ustawienie</dt>
            <dd>{nade.lineup ? `${formatMovement(nade.lineup)} (przybliżone)` : 'brak danych'}</dd>
          </dl>
          {nade.lineup && (
            <div className="mt-2 flex flex-wrap items-center gap-2">
              <code className="min-w-0 text-xs break-all text-text-muted">{setposCommand(nade.lineup)}</code>
              <Button variant="secondary" size="sm" onClick={() => handleCopy(setposCommand(nade.lineup!))}>
                Kopiuj setpos
              </Button>
              <span role="status" className="text-xs text-text-muted">
                {copyState === 'copied' && 'Skopiowano.'}
                {copyState === 'failed' && 'Nie udało się skopiować, zaznacz tekst ręcznie.'}
              </span>
            </div>
          )}
        </details>

        {save.error && (
          <p role="alert" className="text-sm text-danger-400">
            {save.error.message}
          </p>
        )}

        <div className="flex flex-wrap items-center gap-2">
          <Button variant="ghost" size="sm" aria-pressed={isShown} onClick={() => onShow(nade.id)}>
            {isShown ? 'Pokaż wszystkie' : 'Pokaż na radarze'}
          </Button>
          {isInLibrary ? (
            <Link
              to={`/playbook?${libraryParams}`}
              className="ml-auto flex min-h-11 items-center text-sm text-primary-400 underline"
            >
              Już w bibliotece
            </Link>
          ) : (
            <Button size="sm" className="ml-auto" isLoading={save.isPending} onClick={handleSave}>
              Zapisz do biblioteki
            </Button>
          )}
        </div>
      </Card>
    </li>
  )
})
