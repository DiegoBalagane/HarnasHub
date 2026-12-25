import { useState } from 'react'
import type { MapSide, SidedMapPosition } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useMapPositions, useMapTextAnnotations } from '../hooks/useMapStrategy'
import { mapSideLabels, mapSides, sharedAnnotationSide, sideStyles } from '../labels'
import { pinColorFor } from '../pinColors'
import { pinColorSwatch, teamRoleLabels } from '../../roster/labels'
import { AddPositionControl } from './AddPositionControl'
import { AddTextAnnotationControl } from './AddTextAnnotationControl'
import { MapRadar } from './MapRadar'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

interface MapRadarViewProps {
  mapName: MapName
}

/** Per-map starting-position board: text callouts (spots) are shared by both sides and always visible, while player pins
 * belong to one side — the "Strona" control shows that side's pins and is also the side new pins are saved to. */
export function MapRadarView({ mapName }: MapRadarViewProps) {
  const [editSide, setEditSide] = useState<MapSide>('CT')
  const { data: positions, isLoading, isError } = useMapPositions(mapName)
  const annotations = useMapTextAnnotations(mapName)
  const canEdit = useIsCoachOrManager()
  const sidePositions = (positions ?? []).filter((position) => position.side === editSide)

  return (
    <section className="flex w-full flex-col gap-4">
      <div
        className="flex flex-wrap items-center gap-3 text-sm text-text-muted"
        title={mapSideLabels[editSide]}
      >
        <span>Strona:</span>
        <SegmentedControl
          label="Strona"
          options={mapSides.map((side) => ({ id: side, label: side }))}
          value={editSide}
          onChange={setEditSide}
        />
      </div>

      {canEdit && (
        <div className="flex flex-wrap items-center gap-2">
          <AddPositionControl
            mapName={mapName}
            side={editSide}
            placedUserIds={(positions ?? [])
              .filter((position) => position.side === editSide)
              .map((position) => position.userId)}
          />
          <AddTextAnnotationControl mapName={mapName} side={sharedAnnotationSide} />
        </div>
      )}

      {isLoading && <SectionLoading label="Ładowanie pozycji…" />}
      {isError && <SectionError message="Nie udało się pobrać pozycji na mapie." />}

      {positions && (
        <>
          <MapRadar mapName={mapName} positions={sidePositions} annotations={annotations} canEdit={canEdit} />

          <MapLegend positions={sidePositions} />

          <p className="text-xs text-text-subtle">
            {sidePositions.length === 0
              ? `Nikt nie ma jeszcze pozycji na stronie ${editSide} na tej mapie.`
              : canEdit
                ? 'Przeciągnij pinezkę lub notatkę, aby zmienić pozycję (pinezka zapisuje się na swojej stronie), kliknij, aby edytować. Kółkiem myszy przybliżysz mapę.'
                : 'Najedź na pinezkę, aby zobaczyć zawodnika i jego rolę. Kółkiem myszy przybliżysz mapę.'}
          </p>

          <PositionNotesList positions={sidePositions} />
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

/** Readable list of every position's instruction note — the tiny dot on the pin is easy to miss, especially on a phone. */
function PositionNotesList({ positions }: { positions: SidedMapPosition[] }) {
  const withNotes = positions.filter((position) => position.note)

  if (withNotes.length === 0) {
    return null
  }

  return (
    <ul className="flex flex-col gap-2">
      {withNotes.map((position) => (
        <li key={position.id} className="rounded-lg bg-surface-card px-3 py-2 text-sm">
          <span className={`mr-2 text-xs font-bold ${sideStyles[position.side].text}`}>{position.side}</span>
          <span className="font-medium text-text">{position.inGameNickname ?? position.displayName}</span>
          {position.teamRole && (
            <span className="ml-2 text-xs text-text-subtle">({teamRoleLabels[position.teamRole]})</span>
          )}
          <p className="mt-0.5 text-text-muted">{position.note}</p>
        </li>
      ))}
    </ul>
  )
}
