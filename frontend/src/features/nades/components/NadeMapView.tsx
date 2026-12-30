import { useCallback, useRef, useState, type MouseEvent, type PointerEvent } from 'react'
import { Sheet } from '../../../components/ui/Sheet'
import type { MapName, NadeEntry } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { toFraction, useRadarPinDrag } from '../../map-strategy/hooks/useRadarPinDrag'
import { useUpdateNadePosition } from '../hooks/useNades'
import { throwPointsOf } from '../throwPoints'
import { EditNadeForm } from './EditNadeForm'
import { GrenadeLegend } from './GrenadeLegend'
import { NadeDetails } from './NadeDetails'
import { NadePin } from './NadePin'
import { ThrowRadar, type RadarThrow } from './ThrowRadar'
import { UnpositionedNades } from './UnpositionedNades'

interface NadeMapViewProps {
  mapName: MapName
  /** The map's entries, already narrowed by the filters. */
  nades: NadeEntry[]
}

/** Radar of one map's grenade landing spots: every lineup's pin, hover or tap one to see its flight and watch it,
 * drag to reposition. */
export function NadeMapView({ mapName, nades }: NadeMapViewProps) {
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [armedId, setArmedId] = useState<string | null>(null)
  const [hoveredId, setHoveredId] = useState<string | null>(null)
  const [editing, setEditing] = useState<NadeEntry | null>(null)
  const containerRef = useRef<HTMLDivElement>(null)

  const userId = useAuthStore((state) => state.userId)
  const isCoachOrManager = useIsCoachOrManager()
  const updatePosition = useUpdateNadePosition()

  const canEdit = useCallback(
    (nade: NadeEntry) => isCoachOrManager || nade.createdByUserId === userId,
    [isCoachOrManager, userId],
  )

  const positioned = nades.filter((nade) => nade.landingX !== null && nade.landingY !== null)
  const unpositioned = nades.filter((nade) => nade.landingX === null || nade.landingY === null)
  const selected = positioned.find((nade) => nade.id === selectedId)

  const toggleSelected = useCallback((id: string) => {
    setSelectedId((current) => (current === id ? null : id))
    // A tapped pin keeps focus; without this its path would stay after it is tapped closed.
    setHoveredId(null)
  }, [])

  const drag = useRadarPinDrag(containerRef, {
    onTap: (id) => {
      const nade = positioned.find((candidate) => candidate.id === id)
      if (nade) toggleSelected(id)
    },
    onDrop: (id, x, y, done) => {
      const nade = positioned.find((candidate) => candidate.id === id)
      if (!nade || !canEdit(nade)) done()
      else updatePosition.mutate({ nadeId: id, x, y }, { onSettled: done })
    },
  })

  // The throws of the pointed-at and the picked pin; a dragged pin takes the end of its line along.
  const throws: RadarThrow[] = positioned
    .filter((nade) => nade.id === selectedId || nade.id === hoveredId || nade.id === drag.draft?.id)
    .map((nade) => {
      const points = throwPointsOf(nade)
      const dragged = drag.draft?.id === nade.id ? drag.draft : null
      return {
        id: nade.id,
        type: nade.type,
        label: nade.title,
        from: points.from,
        to: dragged ? { x: dragged.x, y: dragged.y } : points.to,
      }
    })

  function handlePinDown(event: PointerEvent<HTMLElement>, nadeId: string) {
    const nade = positioned.find((candidate) => candidate.id === nadeId)
    if (!nade || !canEdit(nade) || nade.landingX === null || nade.landingY === null) return
    drag.start(event, { id: nadeId, x: nade.landingX, y: nade.landingY })
  }

  function handleRadarClick(event: MouseEvent<HTMLImageElement>) {
    // A filter may have hidden the entry that was waiting for its spot.
    if (!armedId || !unpositioned.some((nade) => nade.id === armedId)) return
    const point = toFraction(event.currentTarget.getBoundingClientRect(), event.clientX, event.clientY)
    updatePosition.mutate({ nadeId: armedId, ...point })
    setArmedId(null)
  }

  return (
    <section className="flex w-full flex-col gap-4">
      <ThrowRadar
        mapName={mapName}
        throws={throws}
        markers="origin"
        isAnimated={drag.draft === null}
        surfaceRef={containerRef}
        surfaceProps={{ onPointerMove: drag.move, onPointerUp: drag.end, onPointerCancel: drag.cancel }}
        onRadarClick={handleRadarClick}
        imageClassName={armedId ? 'cursor-copy' : ''}
        className="max-w-3xl"
      >
        {positioned.map((nade) => {
          const dragged = drag.draft?.id === nade.id ? drag.draft : null
          return (
            <NadePin
              key={nade.id}
              nade={nade}
              x={dragged?.x ?? nade.landingX ?? 0}
              y={dragged?.y ?? nade.landingY ?? 0}
              canEdit={canEdit(nade)}
              isSelected={selectedId === nade.id}
              isDragging={dragged !== null}
              onDragStart={handlePinDown}
              onOpen={toggleSelected}
              onHover={setHoveredId}
            />
          )
        })}
      </ThrowRadar>

      <GrenadeLegend />

      <p className="text-xs text-text-subtle">
        {armedId
          ? 'Kliknij na mapie miejsce, w którym spada wybrany granat.'
          : positioned.length === 0
            ? 'Żaden granat na tej mapie nie ma jeszcze pozycji na radarze.'
            : `Kliknij pinezkę, aby zobaczyć tor lotu, film i opis. Przeciągnij ją, aby zmienić miejsce.${
                isCoachOrManager ? '' : ' Możesz zmieniać swoje wpisy.'
              }`}
      </p>

      {selected && (
        <NadeDetails
          nade={selected}
          onClearPosition={
            canEdit(selected)
              ? () => {
                  updatePosition.mutate({ nadeId: selected.id, x: null, y: null })
                  setSelectedId(null)
                }
              : undefined
          }
          isClearing={updatePosition.isPending}
          onEdit={canEdit(selected) ? () => setEditing(selected) : undefined}
          onClose={() => setSelectedId(null)}
        />
      )}

      {unpositioned.length > 0 && (
        <UnpositionedNades nades={unpositioned} canEdit={canEdit} armedId={armedId} onArm={setArmedId} />
      )}

      {editing && (
        <Sheet title="Edytuj granat" onClose={() => setEditing(null)}>
          <EditNadeForm nade={editing} onDone={() => setEditing(null)} />
        </Sheet>
      )}
    </section>
  )
}
