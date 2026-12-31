import { useMemo, useState } from 'react'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Field } from '../../../components/ui/Field'
import { Select } from '../../../components/ui/Input'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { useShowMore } from '../../../components/useShowMore'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import type { EconomyType } from '../../../services/tacticsApi'
import { mapSideLabels, mapSides } from '../../map-strategy/labels'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { plural } from '../../opponentReport/demoLabels'
import { useTacticEffectiveness } from '../hooks/useTacticMatching'
import { useTactics } from '../hooks/useTactics'
import { economyLabels, economyTypes, formatEffectiveness, UNCALIBRATED_MAP_MESSAGE } from '../labels'

interface TacticListProps {
  onSelect: (tacticId: string) => void
  /** Map picked on the Playbook page; undefined lists every map. */
  mapName?: MapName
}

const sideOptions = [
  { id: '', label: 'Obie strony' },
  ...mapSides.map((side) => ({ id: side, label: mapSideLabels[side] })),
] satisfies { id: MapSide | ''; label: string }[]

/** Filterable grid of saved tactics; a card opens its radar. */
export function TacticList({ onSelect, mapName }: TacticListProps) {
  const [side, setSide] = useState<MapSide | ''>('')
  const [economy, setEconomy] = useState<EconomyType | ''>('')
  const canManage = useIsCoachOrManager()
  const {
    data: tactics,
    isLoading,
    isError,
  } = useTactics({ mapName, side: side || undefined, economy: economy || undefined })
  const { visible, hasMore, showMore } = useShowMore(tactics, 20, `${mapName}/${side}/${economy}`)
  const { data: effectiveness } = useTacticEffectiveness(mapName)
  const effectivenessById = useMemo(
    () => new Map((effectiveness?.tactics ?? []).map((item) => [item.tacticId, item])),
    [effectiveness],
  )

  return (
    <div className="flex w-full flex-col gap-4">
      <div className="flex flex-wrap items-end gap-3">
        <SegmentedControl label="Strona" options={sideOptions} value={side} onChange={setSide} />
        <Field label="Ekonomia" className="sm:max-w-56">
          {(control) => (
            <Select
              {...control}
              value={economy}
              onChange={(event) => setEconomy(event.target.value as EconomyType | '')}
            >
              <option value="">Każda ekonomia</option>
              {economyTypes.map((type) => (
                <option key={type} value={type}>
                  {economyLabels[type]}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>

      {isLoading && <SectionLoading label="Ładowanie taktyk…" />}
      {isError && <SectionError message="Nie udało się pobrać taktyk." />}
      {tactics?.length === 0 && (
        <EmptyState
          title={
            side || economy
              ? 'Brak taktyk spełniających filtry.'
              : mapName
                ? 'Brak taktyk na tej mapie.'
                : 'Nie ma jeszcze taktyk.'
          }
          description={
            side || economy
              ? 'Zmień stronę albo ekonomię.'
              : canManage
                ? 'Dodaj taktykę przyciskiem „+ Nowa taktyka” albo zapisz ją z zakładki „Z demek pro”.'
                : 'Dodaje je trener lub manager.'
          }
        />
      )}
      {effectiveness && !effectiveness.mapCalibrated && (
        <p className="text-xs text-warning-300">{UNCALIBRATED_MAP_MESSAGE}</p>
      )}

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        {visible?.map((tactic) => (
          <button
            key={tactic.id}
            type="button"
            onClick={() => onSelect(tactic.id)}
            className="flex min-w-0 flex-col gap-1 rounded-xl bg-surface-card p-4 text-left hover:bg-surface-raised"
          >
            <span className="flex items-center justify-between gap-2">
              <span className="min-w-0 font-medium break-words">{tactic.name}</span>
              <Badge>{economyLabels[tactic.economy]}</Badge>
            </span>
            <span className="text-sm text-text-muted">
              {tactic.mapName} · {mapSideLabels[tactic.side]} · {tactic.stepCount}{' '}
              {plural(tactic.stepCount, 'moment', 'momenty', 'momentów')} · {tactic.throwCount}{' '}
              {plural(tactic.throwCount, 'rzut', 'rzuty', 'rzutów')}
            </span>
            {tactic.note && <span className="line-clamp-2 text-sm text-text-subtle">{tactic.note}</span>}
            {effectiveness?.mapCalibrated && (
              <span className="text-xs text-info-300">
                {formatEffectiveness(effectivenessById.get(tactic.id))}
              </span>
            )}
          </button>
        ))}
      </div>

      {hasMore && (
        <Button variant="secondary" onClick={showMore}>
          Pokaż więcej
        </Button>
      )}
    </div>
  )
}
