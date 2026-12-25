import { memo, useState } from 'react'
import type { OpeningDuel, Side } from '../../../services/matchAnalysisApi'

interface OpeningDuelsMapProps {
  mapName: string
  duels: OpeningDuel[]
}

type SideFilter = Side | ''

const describe = (duel: OpeningDuel) =>
  `R${duel.roundNumber}, ${duel.wonByUs ? 'wygrany' : 'przegrany'}: ${duel.killerName ?? '?'} → ${duel.victimName}${duel.zone ? ` (${duel.zone})` : ''}`

/** Mini-radar of our opening duels: a marker per duel at the victim's spot, a green circle when we won it and a red square when we lost it. */
export const OpeningDuelsMap = memo(function OpeningDuelsMap({ mapName, duels }: OpeningDuelsMapProps) {
  const [side, setSide] = useState<SideFilter>('')
  const positioned = duels.filter((duel) => duel.victimX !== null && duel.victimY !== null)
  const visible = positioned.filter((duel) => side === '' || duel.ourSide === side)

  if (positioned.length === 0) {
    return null
  }

  return (
    <div className="flex flex-col gap-2">
      <ul aria-label="Legenda radaru" className="flex flex-col gap-1 text-xs text-text-muted">
        <li className="flex items-center gap-2">
          <span aria-hidden="true" className="h-3 w-3 shrink-0 rounded-full bg-success-500" />
          zielona (koło) = my zabiliśmy pierwsi
        </li>
        <li className="flex items-center gap-2">
          <span aria-hidden="true" className="h-3 w-3 shrink-0 bg-danger-500" />
          czerwona (kwadrat) = zginął nasz
        </li>
        <li>Znacznik w miejscu śmierci.</li>
      </ul>
      <div className="flex items-center gap-1 text-xs">
        {(['', 'T', 'CT'] as const).map((value) => (
          <button
            key={value || 'all'}
            type="button"
            aria-pressed={side === value}
            onClick={() => setSide(value)}
            className={`max-lg:min-w-11 rounded px-2 py-1 transition ${
              side === value ? 'bg-surface-border text-text' : 'text-text-muted hover:text-text'
            }`}
          >
            {value === '' ? 'Obie strony' : value}
          </button>
        ))}
      </div>
      <div className="relative w-full max-w-md select-none overflow-hidden rounded-lg border border-surface-border bg-surface-page">
        <img
          src={`/maps/${mapName.toLowerCase()}.webp`}
          alt={`Radar mapy ${mapName}`}
          draggable={false}
          className="block h-auto w-full"
        />
        {visible.map((duel) => (
          <div
            key={`${duel.roundNumber}-${duel.victimName}`}
            role="img"
            aria-label={describe(duel)}
            title={describe(duel)}
            className={`absolute h-3 w-3 -translate-x-1/2 -translate-y-1/2 border border-black/50 opacity-80 ${
              duel.wonByUs ? 'rounded-full bg-success-500' : 'bg-danger-500'
            }`}
            style={{ left: `${(duel.victimX ?? 0) * 100}%`, top: `${(duel.victimY ?? 0) * 100}%` }}
          />
        ))}
      </div>
    </div>
  )
})
