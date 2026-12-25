import { useMemo, useState } from 'react'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import type { EconomyType } from '../../../services/tacticsApi'
import { mapNames } from '../../nades/labels'
import { mapSideLabels, mapSides } from '../../map-strategy/labels'
import { useTactics } from '../hooks/useTactics'
import { useTacticEffectiveness } from '../hooks/useTacticMatching'
import { economyLabels, economyTypes, formatEffectiveness, UNCALIBRATED_MAP_MESSAGE } from '../labels'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

interface TacticListProps {
  onSelect: (tacticId: string) => void
  /** Map pre-selected in the filter, e.g. when arriving from the map pool page. */
  initialMapName?: MapName
  /** Map chosen by the host page (Playbook); when set, the built-in map selector is hidden. */
  mapName?: MapName
}

/** Filterable grid of saved tactics — pick a map, side and/or economy, click a card to open its radar. */
export function TacticList({ onSelect, initialMapName, mapName: controlledMapName }: TacticListProps) {
  const [ownMapName, setMapName] = useState<MapName | ''>(initialMapName ?? '')
  const mapName = controlledMapName ?? ownMapName
  const [side, setSide] = useState<MapSide | ''>('')
  const [economy, setEconomy] = useState<EconomyType | ''>('')
  const {
    data: tactics,
    isLoading,
    isError,
  } = useTactics({ mapName: mapName || undefined, side: side || undefined, economy: economy || undefined })
  const { data: effectiveness } = useTacticEffectiveness(mapName || undefined)
  const effectivenessById = useMemo(
    () => new Map((effectiveness?.tactics ?? []).map((item) => [item.tacticId, item])),
    [effectiveness],
  )

  return (
    <div className="flex w-full flex-col gap-4">
      <div className="flex flex-wrap gap-3">
        {controlledMapName === undefined && (
          <select
            value={mapName}
            onChange={(event) => setMapName(event.target.value as MapName | '')}
            className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
          >
            <option value="">Wszystkie mapy</option>
            {mapNames.map((map) => (
              <option key={map} value={map}>
                {map}
              </option>
            ))}
          </select>
        )}

        <div className="flex overflow-hidden rounded-md border border-surface-border">
          <button
            type="button"
            onClick={() => setSide('')}
            className={`px-3 py-2 text-sm ${side === '' ? 'bg-primary-500 text-primary-950' : 'text-text-muted hover:text-white'}`}
          >
            Obie strony
          </button>
          {mapSides.map((option) => (
            <button
              key={option}
              type="button"
              onClick={() => setSide(option)}
              className={`px-3 py-2 text-sm ${
                side === option ? 'bg-primary-500 text-primary-950' : 'text-text-muted hover:text-white'
              }`}
            >
              {mapSideLabels[option]}
            </button>
          ))}
        </div>

        <select
          value={economy}
          onChange={(event) => setEconomy(event.target.value as EconomyType | '')}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        >
          <option value="">Każda ekonomia</option>
          {economyTypes.map((type) => (
            <option key={type} value={type}>
              {economyLabels[type]}
            </option>
          ))}
        </select>
      </div>

      {isLoading && <SectionLoading label="Ładowanie…" />}
      {isError && <SectionError message="Nie udało się pobrać taktyk." />}
      {tactics?.length === 0 && <p className="text-text-muted">Brak taktyk spełniających filtry.</p>}
      {effectiveness && !effectiveness.mapCalibrated && (
        <p className="text-xs text-warning-300">{UNCALIBRATED_MAP_MESSAGE}</p>
      )}

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        {tactics?.map((tactic) => (
          <button
            key={tactic.id}
            type="button"
            onClick={() => onSelect(tactic.id)}
            className="flex flex-col gap-1 rounded-md border border-surface-border p-4 text-left transition hover:border-control-border"
          >
            <div className="flex items-center justify-between">
              <p className="font-medium">{tactic.name}</p>
              <span className="rounded bg-surface-raised px-2 py-0.5 text-xs text-text-muted">
                {economyLabels[tactic.economy]}
              </span>
            </div>
            <p className="text-sm text-text-muted">
              {tactic.mapName} · {mapSideLabels[tactic.side]} · {tactic.pointCount}{' '}
              {tactic.pointCount === 1 ? 'punkt' : 'punktów'}
            </p>
            {tactic.note && <p className="mt-1 line-clamp-2 text-sm text-text-subtle">{tactic.note}</p>}
            {effectiveness?.mapCalibrated && (
              <p className="text-xs text-info-300">{formatEffectiveness(effectivenessById.get(tactic.id))}</p>
            )}
          </button>
        ))}
      </div>
    </div>
  )
}
