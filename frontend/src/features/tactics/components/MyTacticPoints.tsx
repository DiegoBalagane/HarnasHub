import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { MapName } from '../../../services/nadesApi'
import { mapSideLabels } from '../../map-strategy/labels'
import { useMyTacticPoints } from '../hooks/useTactics'

interface MyTacticPointsProps {
  mapName?: MapName
  onSelect: (tacticId: string) => void
}

/** "Moje zadania w taktykach": every point that is yours or your role's, with its tactic one tap away. */
export function MyTacticPoints({ mapName, onSelect }: MyTacticPointsProps) {
  const { data: points, isPending, isError } = useMyTacticPoints(mapName)

  if (isPending) return <SectionLoading label="Ładowanie Twoich zadań…" />
  if (isError) return <SectionError message="Nie udało się pobrać Twoich zadań." />
  if (points.length === 0) {
    return (
      <EmptyState
        title="Nie masz jeszcze punktów w taktykach."
        description="Trener przypisuje je w edytorze taktyki."
      />
    )
  }

  return (
    <ul className="flex w-full max-w-2xl flex-col gap-2">
      {points.map((point) => (
        <li key={`${point.tacticId}-${point.number}`}>
          <button
            type="button"
            onClick={() => onSelect(point.tacticId)}
            className="flex w-full flex-col rounded-xl bg-surface-card p-3 text-left hover:bg-surface-raised"
          >
            <span className="font-medium break-words">
              {point.tacticName} · punkt {point.number}
            </span>
            <span className="text-xs text-text-muted">
              {point.mapName} · {mapSideLabels[point.side]}
            </span>
            {point.description && <span className="text-sm break-words">{point.description}</span>}
            {point.nadeTitle && <span className="text-xs text-text-muted">Granat: {point.nadeTitle}</span>}
          </button>
        </li>
      ))}
    </ul>
  )
}
