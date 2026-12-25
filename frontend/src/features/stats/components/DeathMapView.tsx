import { Select } from '../../../components/ui/Input'
import { useState } from 'react'
import type { DeathPosition, MapSide } from '../../../services/statsApi'

interface DeathMapPlayer {
  key: string
  name: string
  deathPositions: DeathPosition[]
}

interface DeathMapViewProps {
  mapName: string
  players: DeathMapPlayer[]
  /** Chosen player key ('' for all); leave out to let the component keep it itself. */
  selectedPlayer?: string
  onSelectPlayer?: (key: string) => void
}

const sideColor: Record<MapSide, string> = {
  CT: 'bg-side-ct',
  T: 'bg-side-t',
}

type SideFilter = MapSide | ''

/** Shows where every player died on the match's map, colour-coded by side (CT/T). The player and side pickers
 * combine (AND) — e.g. one player + "T" shows only that player's T-side deaths — so a coach can isolate exactly
 * "this player's bad CT positions" instead of only per-player or only per-side. */
export function DeathMapView({ mapName, players, selectedPlayer, onSelectPlayer }: DeathMapViewProps) {
  const [ownFilter, setOwnFilter] = useState('')
  const wanted = selectedPlayer ?? ownFilter
  const setPlayerFilter = onSelectPlayer ?? setOwnFilter
  const [sideFilter, setSideFilter] = useState<SideFilter>('')

  const playersWithDeaths = players.filter((player) => player.deathPositions.length > 0)

  // An unknown key from a stale link means "all players".
  const playerFilter = playersWithDeaths.some((player) => player.key === wanted) ? wanted : ''

  const visibleDeaths = playersWithDeaths
    .filter((player) => playerFilter === '' || player.key === playerFilter)
    .flatMap((player) =>
      player.deathPositions
        .filter((death) => sideFilter === '' || death.side === sideFilter)
        .map((death, index) => ({ key: `${player.key}-${index}`, name: player.name, death })),
    )

  if (playersWithDeaths.length === 0) {
    return null
  }

  const isNarrowed = playerFilter !== '' || sideFilter !== ''

  return (
    <div className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="text-sm font-medium">Mapa śmierci — {mapName}</h3>
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <div className="flex items-center gap-1 rounded-lg border border-control-border p-0.5">
            {(['', 'CT', 'T'] as const).map((side) => (
              <button
                key={side || 'all'}
                type="button"
                onClick={() => setSideFilter(side)}
                className={`flex min-h-9 items-center gap-1 rounded px-2 py-1 transition ${
                  sideFilter === side ? 'bg-surface-border text-text' : 'text-text-muted hover:text-text'
                }`}
              >
                {side !== '' && <span className={`h-2 w-2 rounded-full ${sideColor[side]}`} />}
                {side === '' ? 'Obie strony' : side}
              </button>
            ))}
          </div>
          <Select
            value={playerFilter}
            onChange={(event) => setPlayerFilter(event.target.value)}
            aria-label="Gracz na mapie"
          >
            <option value="">Wszyscy gracze</option>
            {playersWithDeaths.map((player) => (
              <option key={player.key} value={player.key}>
                {player.name} ({player.deathPositions.length})
              </option>
            ))}
          </Select>
        </div>
      </div>

      <div className="relative w-full max-w-md select-none overflow-hidden rounded-lg border border-surface-border bg-surface-page">
        <img
          src={`/maps/${mapName.toLowerCase()}.webp`}
          alt={`Radar mapy ${mapName}`}
          draggable={false}
          className="block h-auto w-full"
        />
        {visibleDeaths.map(({ key, name, death }) => (
          <div
            key={key}
            title={name}
            className={`absolute h-2.5 w-2.5 -translate-x-1/2 -translate-y-1/2 rounded-full border border-black/40 ${sideColor[death.side]} ${
              isNarrowed ? 'opacity-90' : 'opacity-60'
            }`}
            style={{ left: `${death.x * 100}%`, top: `${death.y * 100}%` }}
          />
        ))}
      </div>

      <p className="text-xs text-text-subtle">
        {isNarrowed
          ? 'Zawężony widok — pomaga zauważyć powtarzające się złe pozycje.'
          : 'Zgony wszystkich graczy naraz — wybierz stronę i/albo gracza z listy, żeby zawęzić widok.'}
      </p>
    </div>
  )
}
