import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { formatRoundTime } from '../../tactics/components/import/demoImport'
import { approachOf, formatMovement, formatPitch, setposCommand, type LineupStance } from '../lineup'
import type { RadarPoint } from '../throwPoints'
import { AimArrow } from './AimArrow'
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
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'failed'>('idle')

  if (!lineup) return <p className="text-sm text-text-muted">Brak danych o tym, jak rzucić.</p>

  const command = setposCommand(lineup)
  const approach = approachOf(lineup)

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
      {showRadar && from && (
        <ThrowRadar
          mapName={mapName}
          throws={[{ id: 'stance', type, from, to: null }]}
          markers="origin"
          className="max-w-xs"
        >
          <AimArrow mapName={mapName} from={from} lineup={lineup} />
        </ThrowRadar>
      )}

      <ol className="list-decimal pl-5">
        <li>Stań: {zone ? `${zone} (znacznik na radarze)` : 'w miejscu zaznaczonym na radarze'}.</li>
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
