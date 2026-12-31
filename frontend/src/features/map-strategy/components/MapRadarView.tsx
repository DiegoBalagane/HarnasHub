import type { MapSide, SidedMapPosition } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useMapPositions, useMapTextAnnotations } from '../hooks/useMapStrategy'
import { mapSides, sharedAnnotationSide, sideStyles } from '../labels'
import { pinColorFor } from '../pinColors'
import { pinColorSwatch, teamRoleLabels } from '../../roster/labels'
import { AddPositionControl } from './AddPositionControl'
import { AddTextAnnotationControl } from './AddTextAnnotationControl'
import { MapRadar } from './MapRadar'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

interface MapRadarViewProps {
  mapName: MapName
  side: MapSide
}

/** Per-map starting-position board: text callouts (spots) are shared by both sides and always visible, while player pins
 * belong to one side — the `side` shown is also the side new pins are saved to. */
export function MapRadarView({ mapName, side }: MapRadarViewProps) {
  const { data: positions, isLoading, isError } = useMapPositions(mapName)
  const annotations = useMapTextAnnotations(mapName)
  const canEdit = useIsCoachOrManager()
  const userId = useAuthStore((state) => state.userId)
  const sidePositions = (positions ?? []).filter((position) => position.side === side)

  return (
    <section className="flex w-full flex-col gap-4">
      {canEdit && (
        <div className="flex flex-wrap items-center gap-2">
          <AddPositionControl
            mapName={mapName}
            side={side}
            placedUserIds={sidePositions.map((position) => position.userId)}
          />
          <AddTextAnnotationControl mapName={mapName} side={sharedAnnotationSide} />
        </div>
      )}

      {isLoading && <SectionLoading label="Ładowanie pozycji…" />}
      {isError && <SectionError message="Nie udało się pobrać pozycji na mapie." />}

      {positions && (
        <>
          <MapRadar
            mapName={mapName}
            positions={sidePositions}
            annotations={annotations}
            canEdit={canEdit}
            ownUserId={userId}
          />

          <MapLegend positions={sidePositions} />

          <p className="text-xs text-text-subtle">
            {sidePositions.length === 0 ? (
              `Nikt nie ma jeszcze pozycji na stronie ${side} na tej mapie.`
            ) : (
              <>
                {canEdit
                  ? 'Przeciągnij pinezkę lub notatkę, aby zmienić pozycję (pinezka zapisuje się na swojej stronie), kliknij, aby edytować.'
                  : 'Kto gdzie stoi i co robi, opisuje lista pod radarem.'}
                {/* A touch screen has no wheel. */}
                <span className="pointer-coarse:hidden"> Kółkiem myszy przybliżysz mapę.</span>
              </>
            )}
          </p>

          <PositionNotesList positions={sidePositions} ownUserId={userId} />
        </>
      )}
    </section>
  )
}

/** Legend under the radar: what the side rings mean plus every visible player with their pin colour. */
function MapLegend({ positions }: { positions: SidedMapPosition[] }) {
  const players = new Map<string, SidedMapPosition>()
  for (const position of positions) players.set(position.userId, players.get(position.userId) ?? position)

  return (
    <div aria-label="Legenda" className="flex flex-wrap items-center gap-x-4 gap-y-2 text-xs text-text-muted">
      {mapSides.map((side) => (
        <span key={side} className="flex items-center gap-1.5">
          <span className={`h-3.5 w-3.5 rounded-full ring-2 ${sideStyles[side].ring}`} />
          {side === 'T' ? 'T — atak' : 'CT — obrona'}
        </span>
      ))}
      {[...players.values()].map((player) => (
        <span key={player.userId} className="flex items-center gap-1.5">
          <span
            className={`h-3 w-3 rounded-full ${player.pinColor ? pinColorSwatch[player.pinColor] : pinColorFor(player.userId)}`}
          />
          {player.inGameNickname ?? player.displayName}
        </span>
      ))}
    </div>
  )
}

/** Every named or described position, mine first — a pin's tooltip does not exist on a phone. */
function PositionNotesList({
  positions,
  ownUserId,
}: {
  positions: SidedMapPosition[]
  ownUserId: string | null
}) {
  const described = positions
    .filter((position) => position.label || position.note)
    .sort((a, b) => Number(b.userId === ownUserId) - Number(a.userId === ownUserId))

  if (described.length === 0) {
    return null
  }

  return (
    <ul aria-label="Opisy pozycji" className="flex flex-col gap-2">
      {described.map((position) => (
        <li key={position.id} className="rounded-lg bg-surface-card px-3 py-2 text-sm">
          <span className={`mr-2 text-xs font-bold ${sideStyles[position.side].text}`}>{position.side}</span>
          <span className="font-medium text-text">{position.inGameNickname ?? position.displayName}</span>
          {position.teamRole && (
            <span className="ml-2 text-xs text-text-subtle">({teamRoleLabels[position.teamRole]})</span>
          )}
          {position.label && <p className="mt-0.5 font-medium break-words">{position.label}</p>}
          {position.note && <p className="mt-0.5 break-words text-text-muted">{position.note}</p>}
        </li>
      ))}
    </ul>
  )
}
