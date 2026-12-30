import { useId, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { formatRoundTime } from '../../tactics/components/import/demoImport'
import { mapAspectRatios } from '../labels'
import { aimPoint, formatMovement, formatPitch, setposCommand, type LineupStance } from '../lineup'
import type { RadarPoint } from '../throwPoints'
import { ThrowRadar } from './ThrowRadar'

interface HowToThrowProps {
  mapName: MapName
  type: GrenadeType
  lineup: LineupStance | null
  /** Radar spot of the thrower at the release. */
  from: RadarPoint | null
  /** Seconds since the end of freeze time. */
  second?: number | null
  /** Name of the map area to stand in, when known. */
  zone?: string | null
  /** Off where the caller already shows the spot on its own radar. */
  showRadar?: boolean
}

const AIM_ARROW_LENGTH = 0.12
const percent = (fraction: number) => `${fraction * 100}%`

/** Where to stand, which way to aim and how to move for a throw taken from a demo, with the console command for a
 * practice server. */
export function HowToThrow({
  mapName,
  type,
  lineup,
  from,
  second = null,
  zone = null,
  showRadar = true,
}: HowToThrowProps) {
  const arrowId = useId()
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'failed'>('idle')

  if (!lineup) return <p className="text-sm text-text-muted">Brak danych o tym, jak rzucić.</p>

  const command = setposCommand(lineup)
  const approach =
    lineup.approachX != null && lineup.approachY != null ? { x: lineup.approachX, y: lineup.approachY } : null
  const aim = from && aimPoint(from, lineup.yaw, AIM_ARROW_LENGTH, mapAspectRatios[mapName])

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(command)
      setCopyState('copied')
    } catch {
      setCopyState('failed')
    }
  }

  return (
    <div className="flex flex-col gap-2 text-sm">
      {showRadar && from && aim && (
        <ThrowRadar
          mapName={mapName}
          throws={[{ id: 'stance', type, from, to: null }]}
          markers="origin"
          className="max-w-xs"
        >
          <svg aria-hidden="true" className="pointer-events-none absolute inset-0 h-full w-full">
            <defs>
              <marker
                id={arrowId}
                viewBox="0 0 10 10"
                refX={9}
                refY={5}
                markerWidth={10}
                markerHeight={10}
                markerUnits="userSpaceOnUse"
                orient="auto"
              >
                <path d="M0 0L10 5L0 10z" fill="#fff" />
              </marker>
            </defs>
            {approach && (
              <line
                x1={percent(approach.x)}
                y1={percent(approach.y)}
                x2={percent(from.x)}
                y2={percent(from.y)}
                stroke="#fff"
                strokeWidth={2}
                strokeDasharray="4 3"
              />
            )}
            <line
              x1={percent(from.x)}
              y1={percent(from.y)}
              x2={percent(aim.x)}
              y2={percent(aim.y)}
              stroke="#fff"
              strokeWidth={2.5}
              markerEnd={`url(#${arrowId})`}
            />
          </svg>
        </ThrowRadar>
      )}

      <ol className="list-decimal pl-5">
        <li>Stań: {zone ?? 'w miejscu zaznaczonym na radarze'}.</li>
        <li>Celuj w stronę strzałki, {formatPitch(lineup.pitch)}.</li>
        <li>Rzuć {formatMovement(lineup)}.</li>
      </ol>
      {(approach || lineup.movement === 'Running' || lineup.movement === 'Jumping') && (
        <p className="text-text-muted">
          To miejsce wypuszczenia granatu. Zacznij wcześniej{approach ? ', według przerywanej strzałki' : ''}.
        </p>
      )}
      {second !== null && (
        <p className="text-text-muted">Kiedy: {formatRoundTime(second)} od startu rundy.</p>
      )}

      <div className="flex flex-wrap items-center gap-2">
        <Button variant="secondary" size="sm" onClick={handleCopy}>
          Kopiuj setpos
        </Button>
        <span role="status" className="text-xs text-text-muted">
          {copyState === 'copied' && 'Skopiowano.'}
          {copyState === 'failed' && 'Nie udało się skopiować, zaznacz tekst ręcznie.'}
        </span>
      </div>
      <code className="text-xs break-all text-text-muted">{command}</code>

      <details>
        <summary className="flex min-h-11 cursor-pointer items-center text-text-muted">
          Jak użyć na serwerze
        </summary>
        <ol className="list-decimal pl-5">
          <li>Włącz własny serwer z tą mapą.</li>
          <li>
            W konsoli wpisz <code>sv_cheats 1</code>.
          </li>
          <li>Wklej skopiowaną komendę. Staniesz w miejscu rzutu z ustawionym celownikiem (przybliżone).</li>
          <li>Rzuć {formatMovement(lineup)}.</li>
        </ol>
      </details>

      <p className="text-xs text-text-subtle">
        Z demki nie wiadomo, którym przyciskiem myszy rzucono ani na co dokładnie celować. Najpewniej pokaże
        to film.
      </p>
    </div>
  )
}
