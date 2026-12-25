import { useCallback, useRef, useState, type MouseEvent, type PointerEvent } from 'react'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import type { GrenadeType, MapName, NadeEntry } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { toFraction, useRadarPinDrag } from '../../map-strategy/hooks/useRadarPinDrag'
import { useNades, useUpdateNadePosition } from '../hooks/useNades'
import { grenadeTypeColors, grenadeTypeLabels, grenadeTypes } from '../labels'
import { NadeDetails } from './NadeDetails'
import { NadePin } from './NadePin'
import { UnpositionedNades } from './UnpositionedNades'

interface NadeMapViewProps {
  mapName: MapName
}

/** Radar of one map's grenade landing spots: every lineup's pin, tap one to watch it, drag to reposition. */
export function NadeMapView({ mapName }: NadeMapViewProps) {
  const [visibleTypes, setVisibleTypes] = useState<Set<GrenadeType>>(new Set(grenadeTypes))
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [armedId, setArmedId] = useState<string | null>(null)
  const containerRef = useRef<HTMLDivElement>(null)

  const userId = useAuthStore((state) => state.userId)
  const isCoachOrManager = useIsCoachOrManager()
  const { data: nades, isLoading, isError } = useNades({ mapName })
  const updatePosition = useUpdateNadePosition()

  const canEdit = useCallback(
    (nade: NadeEntry) => isCoachOrManager || nade.createdByUserId === userId,
    [isCoachOrManager, userId],
  )

  const shown = (nades ?? []).filter((nade) => visibleTypes.has(nade.type))
  const positioned = shown.filter((nade) => nade.landingX !== null && nade.landingY !== null)
  const unpositioned = shown.filter((nade) => nade.landingX === null || nade.landingY === null)
  const selected = positioned.find((nade) => nade.id === selectedId)

  const drag = useRadarPinDrag(containerRef, {
    onTap: (id) => {
      const nade = positioned.find((candidate) => candidate.id === id)
      if (nade && canEdit(nade)) setSelectedId((current) => (current === id ? null : id))
    },
    onDrop: (id, x, y, done) => {
      const nade = positioned.find((candidate) => candidate.id === id)
      if (!nade || !canEdit(nade)) done()
      else updatePosition.mutate({ nadeId: id, x, y }, { onSettled: done })
    },
  })

  function handlePinDown(event: PointerEvent<HTMLDivElement>, nadeId: string) {
    const nade = positioned.find((candidate) => candidate.id === nadeId)
    if (!nade || nade.landingX === null || nade.landingY === null) return
    drag.start(event, { id: nadeId, x: nade.landingX, y: nade.landingY })
  }

  function handleRadarClick(event: MouseEvent<HTMLImageElement>) {
    if (!armedId) return
    const point = toFraction(event.currentTarget.getBoundingClientRect(), event.clientX, event.clientY)
    updatePosition.mutate({ nadeId: armedId, ...point })
    setArmedId(null)
  }

  function toggleType(type: GrenadeType) {
    setVisibleTypes((current) => {
      const next = new Set(current)
      if (!next.delete(type)) next.add(type)
      return next
    })
  }

  return (
    <section className="flex w-full flex-col gap-4">
      <div className="flex flex-wrap gap-2" role="group" aria-label="Typy granatów na radarze">
        {grenadeTypes.map((type) => (
          <button
            key={type}
            type="button"
            aria-pressed={visibleTypes.has(type)}
            onClick={() => toggleType(type)}
            className={`flex min-h-11 items-center gap-2 rounded-lg border px-3 text-sm ${
              visibleTypes.has(type)
                ? 'border-control-border text-text'
                : 'border-surface-border text-text-subtle'
            }`}
          >
            <span className={`h-2 w-2 rounded-full ${grenadeTypeColors[type]}`} />
            {grenadeTypeLabels[type]}
          </button>
        ))}
      </div>

      {isLoading && <SectionLoading label="Ładowanie granatów…" />}
      {isError && <SectionError message="Nie udało się pobrać granatów." />}

      {nades && (
        <>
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
        </>
      )}
    </section>
  )
}
