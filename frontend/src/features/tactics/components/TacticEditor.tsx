import { useRef, useState, type MouseEvent, type PointerEvent } from 'react'
import { confirmAction } from '../../../components/confirmAction'
import { isAtLeast } from '../../../components/useExitClose'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { ReadReceiptBar } from '../../read-receipts/components/ReadReceiptBar'
import { toFraction, useRadarPinDrag } from '../../map-strategy/hooks/useRadarPinDrag'
import { mapSideLabels } from '../../map-strategy/labels'
import { useTacticEffectiveness } from '../hooks/useTacticMatching'
import { useDeleteTactic, useTacticDetail, useUpdateTactic } from '../hooks/useTactics'
import { economyLabels, formatEffectiveness, UNCALIBRATED_MAP_MESSAGE } from '../labels'
import { TacticDetailsForm, type TacticDetails } from './TacticDetailsForm'
import { TacticPin } from './TacticPin'
import { TacticPointEditor } from './TacticPointEditor'
import { useUnsavedWork } from '../../../components/useUnsavedWork'
import type { TeamRole } from '../../../services/rosterApi'
import type { TacticDetail } from '../../../services/tacticsApi'
import { toUpdatePayload } from '../tacticPayload'

interface TacticEditorProps {
  tacticId: string
  onClose: () => void
}

/** A point of the first step with a key local to this editor. */
interface WorkingPoint {
  id: string
  x: number
  y: number
  description: string | null
  nadeEntryId: string | null
  assignedUserId?: string | null
  assignedRole?: TeamRole | null
}

/** This editor works on the points of the first step only; the other steps are sent back as they are. */
function editablePoints(tactic: TacticDetail) {
  return tactic.steps[0]?.points ?? []
}

/** The saved part of a tactic in one comparable form. */
function editableContent(
  name: string,
  economy: string,
  note: string | null,
  points: Omit<WorkingPoint, 'id'>[],
) {
  const pins = points.map((p) => [
    p.x,
    p.y,
    p.description,
    p.nadeEntryId,
    p.assignedUserId ?? null,
    p.assignedRole ?? null,
  ])
  return JSON.stringify([name, economy, note ?? '', pins])
}

/** Radar view of a tactic's first step; Coach/Manager drag pins, attach notes and nade lineups, and save once.
 * Small screens start in preview so that scrolling does not move pins by accident. */
export function TacticEditor({ tacticId, onClose }: TacticEditorProps) {
  const { data: tactic, isLoading, isError } = useTacticDetail(tacticId)
  const canManage = useIsCoachOrManager()
  const [isEditing, setIsEditing] = useState(() => isAtLeast(1024))
  const canEdit = canManage && isEditing
  const updateTactic = useUpdateTactic(tacticId)
  const deleteTactic = useDeleteTactic()
  const { data: effectiveness } = useTacticEffectiveness(tactic?.mapName)

  const containerRef = useRef<HTMLDivElement>(null)
  const [details, setDetails] = useState<TacticDetails>({ name: '', economy: 'Eco', note: '' })
  const [points, setPoints] = useState<WorkingPoint[]>([])
  const [selectedId, setSelectedId] = useState<string | null>(null)

  // The form is filled from the server copy, and refilled whenever that copy changes.
  const [loadedTactic, setLoadedTactic] = useState<typeof tactic>(undefined)
  if (tactic && tactic !== loadedTactic) {
    setLoadedTactic(tactic)
    setDetails({ name: tactic.name, economy: tactic.economy, note: tactic.note ?? '' })
    setPoints(editablePoints(tactic).map((point) => ({ ...point, id: crypto.randomUUID() })))
  }

  useUnsavedWork(
    loadedTactic !== undefined &&
      editableContent(details.name, details.economy, details.note, points) !==
        editableContent(
          loadedTactic.name,
          loadedTactic.economy,
          loadedTactic.note,
          editablePoints(loadedTactic),
        ),
  )

  const drag = useRadarPinDrag(containerRef, {
    onTap: (id) => setSelectedId((current) => (current === id ? null : id)),
    onDrop: (id, x, y, done) => {
      if (canEdit)
        setPoints((current) => current.map((point) => (point.id === id ? { ...point, x, y } : point)))
      done()
    },
  })

  function handlePinDown(event: PointerEvent<HTMLDivElement>, pointId: string) {
    const point = points.find((candidate) => candidate.id === pointId)
    if (!point) return
    if (canEdit) drag.start(event, point)
    else setSelectedId((current) => (current === pointId ? null : pointId))
  }

  function handleRadarClick(event: MouseEvent<HTMLImageElement>) {
    if (!canEdit) return
    const position = toFraction(event.currentTarget.getBoundingClientRect(), event.clientX, event.clientY)
    const point: WorkingPoint = { id: crypto.randomUUID(), ...position, description: null, nadeEntryId: null }
    setPoints((current) => [...current, point])
    setSelectedId(point.id)
  }

  function handleSave() {
    if (!tactic) return
    const payload = toUpdatePayload(tactic)
    const saved = points.map(({ x, y, description, nadeEntryId, assignedUserId, assignedRole }) => ({
      x,
      y,
      description,
      nadeEntryId,
      assignedUserId,
      assignedRole,
    }))
    updateTactic.mutate({
      ...payload,
      name: details.name,
      economy: details.economy,
      note: details.note || null,
      steps: payload.steps.map((step, index) => (index === 0 ? { ...step, points: saved } : step)),
    })
  }

  async function handleDelete() {
    const confirmed = await confirmAction({
      title: 'Usunąć taktykę?',
      message: `„${details.name}” zniknie na stałe razem z momentami i punktami.`,
    })
    if (confirmed) deleteTactic.mutate(tacticId, { onSuccess: onClose })
  }

  if (isLoading) return <SectionLoading label="Ładowanie taktyki…" />
  if (isError || !tactic) return <SectionError message="Nie udało się pobrać taktyki." />

  const selectedIndex = points.findIndex((point) => point.id === selectedId)
  const selected = points[selectedIndex]
  const stats = effectiveness?.tactics.find((item) => item.tacticId === tacticId)

  return (
    <div className="flex w-full flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <Button variant="ghost" onClick={onClose}>
          ← Wróć do listy
        </Button>
        <span className="text-xs text-text-subtle">
          {tactic.mapName} · {mapSideLabels[tactic.side]}
          {effectiveness &&
            (effectiveness.mapCalibrated
              ? ` · ${formatEffectiveness(stats)}`
              : ` · ${UNCALIBRATED_MAP_MESSAGE}`)}
        </span>
      </div>

      {canEdit ? (
        <TacticDetailsForm
          value={details}
          onChange={setDetails}
          onSave={handleSave}
          onDelete={handleDelete}
          isSaving={updateTactic.isPending}
          isDeleting={deleteTactic.isPending}
          hasSaveError={updateTactic.isError}
        />
      ) : (
        <div className="rounded-xl bg-surface-card p-4">
          <div className="flex items-center justify-between gap-2">
            <p className="min-w-0 text-lg font-medium break-words">{tactic.name}</p>
            <Badge>{economyLabels[tactic.economy]}</Badge>
          </div>
          {tactic.note && <p className="mt-1 text-sm text-text-muted">{tactic.note}</p>}
          {canManage && (
            <div className="mt-3 flex flex-wrap items-center gap-3">
              <Button variant="secondary" onClick={() => setIsEditing(true)}>
                Edytuj
              </Button>
              <p className="text-xs text-text-subtle">Wygodniej edytować na komputerze.</p>
            </div>
          )}
        </div>
      )}

      <ReadReceiptBar kind="Tactic" targetId={tacticId} />

      <p className="text-xs text-text-subtle">
        {canEdit
          ? 'Kliknij puste miejsce na radarze, aby dodać punkt. Przeciągnij pinezkę, aby ją przesunąć, kliknij, aby edytować opis.'
          : 'Kliknij pinezkę, aby zobaczyć opis tego punktu.'}
      </p>

      {/* On desktop the radar fits the window height and the point texts stand beside it. */}
      <div className="flex flex-col gap-4 lg:grid lg:grid-cols-[minmax(0,min(48rem,calc(100dvh-8rem)))_minmax(15rem,1fr)] lg:items-start">
        <div
          ref={containerRef}
          onPointerMove={drag.move}
          onPointerUp={drag.end}
          onPointerCancel={drag.cancel}
          className="relative w-full max-w-3xl overflow-hidden rounded-xl bg-surface-page select-none"
        >
          <img
            src={`/maps/${tactic.mapName.toLowerCase()}.webp`}
            alt={`Radar mapy ${tactic.mapName}`}
            draggable={false}
            onClick={handleRadarClick}
            className={`block h-auto w-full ${canEdit ? 'cursor-copy' : ''}`}
          />
          {points.map((point, index) => {
            const dragged = drag.draft?.id === point.id ? drag.draft : null
            return (
              <TacticPin
                key={point.id}
                pointId={point.id}
                displayNumber={index + 1}
                x={dragged?.x ?? point.x}
                y={dragged?.y ?? point.y}
                hasDescription={Boolean(point.description)}
                isSelected={selectedId === point.id}
                isDragging={dragged !== null}
                canEdit={canEdit}
                onDragStart={handlePinDown}
              />
            )
          })}
        </div>

        <div className="flex min-w-0 flex-col gap-4 lg:max-h-[calc(100dvh-8rem)] lg:overflow-y-auto">
          {selected && (
            <TacticPointEditor
              key={selected.id}
              displayNumber={selectedIndex + 1}
              mapName={tactic.mapName}
              description={selected.description ?? ''}
              nadeEntryId={selected.nadeEntryId}
              assignee={selected}
              canEdit={canEdit}
              onChange={(changes) =>
                setPoints((current) =>
                  current.map((point) => (point.id === selected.id ? { ...point, ...changes } : point)),
                )
              }
              onRemove={() => {
                setPoints((current) => current.filter((point) => point.id !== selected.id))
                setSelectedId(null)
              }}
              onClose={() => setSelectedId(null)}
            />
          )}

          {points.some((point) => point.description) && (
            <ul className="flex flex-col gap-2">
              {points.map(
                (point, index) =>
                  point.description && (
                    <li key={point.id} className="rounded-lg bg-surface-card px-3 py-2 text-sm">
                      <span className="font-medium text-text">Punkt {index + 1}</span>
                      <p className="mt-0.5 text-text-muted">{point.description}</p>
                    </li>
                  ),
              )}
            </ul>
          )}
        </div>
      </div>
    </div>
  )
}
