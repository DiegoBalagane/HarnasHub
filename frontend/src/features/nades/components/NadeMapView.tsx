import { useCallback, useRef, useState, type MouseEvent, type PointerEvent } from 'react'
import type { MapName, NadeEntry } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { toFraction, useRadarPinDrag } from '../../map-strategy/hooks/useRadarPinDrag'
import { useUpdateNadePosition } from '../hooks/useNades'
import { NadeDetails } from './NadeDetails'
import { NadePin } from './NadePin'
import { UnpositionedNades } from './UnpositionedNades'

interface NadeMapViewProps {
  mapName: MapName
  /** The map's entries, already narrowed by the filters. */
  nades: NadeEntry[]
}

/** Radar of one map's grenade landing spots: every lineup's pin, tap one to watch it, drag to reposition. */
export function NadeMapView({ mapName, nades }: NadeMapViewProps) {
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [armedId, setArmedId] = useState<string | null>(null)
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

  const toggleSelected = useCallback(
    (id: string) => setSelectedId((current) => (current === id ? null : id)),
    [],
  )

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
      <div
        ref={containerRef}
        onPointerMove={drag.move}
        onPointerUp={drag.end}
        onPointerCancel={drag.cancel}
        className="relative w-full max-w-3xl overflow-hidden rounded-xl bg-surface-page select-none"
      >
        <img
          src={`/maps/${mapName.toLowerCase()}.webp`}
          alt={`Radar mapy ${mapName}`}
          draggable={false}
          onClick={handleRadarClick}
          className={`block h-auto w-full ${armedId ? 'cursor-copy' : ''}`}
        />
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
            />
          )
        })}
      </div>

      <p className="text-xs text-text-subtle">
        {armedId
          ? 'Kliknij na mapie, aby ustawić pozycję wybranego granatu.'
          : positioned.length === 0
            ? 'Żaden granat na tej mapie nie ma jeszcze pozycji na radarze.'
            : 'Kliknij pinezkę, aby zobaczyć wideo i opis. Przeciągnij, aby zmienić pozycję (własne wpisy lub coach/manager).'}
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
          onClose={() => setSelectedId(null)}
        />
      )}

      {unpositioned.length > 0 && (
        <UnpositionedNades nades={unpositioned} canEdit={canEdit} armedId={armedId} onArm={setArmedId} />
      )}
    </section>
  )
}
