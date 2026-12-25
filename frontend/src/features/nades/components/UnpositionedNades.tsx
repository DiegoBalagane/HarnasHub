import { Button } from '../../../components/ui/Button'
import type { NadeEntry } from '../../../services/nadesApi'
import { grenadeTypeColors, grenadeTypeLabels } from '../labels'

interface UnpositionedNadesProps {
  nades: NadeEntry[]
  canEdit: (nade: NadeEntry) => boolean
  /** Nade waiting for a tap on the radar. */
  armedId: string | null
  onArm: (nadeId: string) => void
}

/** Grenades of the map that have no landing spot yet, with a button to place each. */
export function UnpositionedNades({ nades, canEdit, armedId, onArm }: UnpositionedNadesProps) {
  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm font-medium text-text-muted">Bez pozycji na mapie</p>
      <ul className="flex flex-col gap-2">
        {nades.map((nade) => (
          <li
            key={nade.id}
            className="flex min-h-14 items-center justify-between gap-3 rounded-lg bg-surface-card px-3 py-2 text-sm"
          >
            <span className="min-w-0 break-words">
              <span className={`mr-2 inline-block h-2 w-2 rounded-full ${grenadeTypeColors[nade.type]}`} />
              {nade.title}
              <span className="ml-2 text-xs text-text-subtle">{grenadeTypeLabels[nade.type]}</span>
            </span>
            {canEdit(nade) && (
              <Button
                variant="secondary"
                size="sm"
                disabled={armedId === nade.id}
                onClick={() => onArm(nade.id)}
              >
                {armedId === nade.id ? 'Kliknij na mapie…' : 'Ustaw pozycję'}
              </Button>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
