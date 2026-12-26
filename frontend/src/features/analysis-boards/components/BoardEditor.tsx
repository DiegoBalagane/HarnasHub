import { useEffect, useState } from 'react'
import { isAtLeast } from '../../../components/useExitClose'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { mapNames } from '../../nades/labels'
import type { AnalysisBoard } from '../../../services/analysisBoardsApi'
import { analysisBoardsApi } from '../../../services/analysisBoardsApi'
import type { MapName } from '../../../services/nadesApi'
import { BoardCanvas } from '../canvas/BoardCanvas'
import type { Stroke } from '../canvas/types'
import { useCreateBoard, useUpdateBoard } from '../hooks/useAnalysisBoards'
import { confirmAction } from '../../../components/confirmAction'
import { brushColors } from '../canvas/brushColors'
import { BoardToolbar } from './BoardToolbar'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface BoardEditorProps {
  /** Omitted when creating a brand new board. */
  board?: AnalysisBoard
  /** Only used (and only editable) when creating a new board — an existing one keeps the map it was created for. */
  defaultMapName: MapName
  onClose: () => void
}

/** Full-featured drawing editor: pen color/thickness, undo, clear, and a background that's either the built-in
 * radar for the board's map or a coach-uploaded screenshot, pasteable with Ctrl+V or picked from a file. */
export function BoardEditor({ board, defaultMapName, onClose }: BoardEditorProps) {
  const [mapName, setMapName] = useState<MapName>(board?.mapName ?? defaultMapName)
  const [title, setTitle] = useState(board?.title ?? '')
  const [strokes, setStrokes] = useState<Stroke[]>(() =>
    board ? (JSON.parse(board.strokesJson) as Stroke[]) : [],
  )
  const [color, setColor] = useState(brushColors[0])
  const [width, setWidth] = useState(6)
  // Local object URL for an image just pasted/picked but not yet uploaded — shown immediately, uploaded on save.
  const [pendingImageFile, setPendingImageFile] = useState<Blob | null>(null)
  const [pendingImagePreview, setPendingImagePreview] = useState<string | null>(null)
  const [backgroundCleared, setBackgroundCleared] = useState(false)
  const [uploadError, setUploadError] = useState(false)

  // Small screens open a saved board as a preview so that scrolling does not draw on it.
  const [isEditing, setIsEditing] = useState(() => !board || isAtLeast(1024))

  const createBoard = useCreateBoard()
  const updateBoard = useUpdateBoard()
  const isSaving = createBoard.isPending || updateBoard.isPending
  useUnsavedWork(
    title !== (board?.title ?? '') ||
      JSON.stringify(strokes) !== JSON.stringify(board ? JSON.parse(board.strokesJson) : []) ||
      pendingImageFile !== null ||
      backgroundCleared ||
      isSaving,
  )

  // Ctrl+V anywhere while the editor is open sets a pasted screenshot as the background.
  useEffect(() => {
    function handlePaste(event: ClipboardEvent) {
      const item = [...(event.clipboardData?.items ?? [])].find((candidate) =>
        candidate.type.startsWith('image/'),
      )
      const file = item?.getAsFile()
      if (!file) return
      event.preventDefault()
      applyPendingImage(file)
    }

    document.addEventListener('paste', handlePaste)
    return () => document.removeEventListener('paste', handlePaste)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    return () => {
      if (pendingImagePreview) URL.revokeObjectURL(pendingImagePreview)
    }
  }, [pendingImagePreview])

  function applyPendingImage(file: Blob) {
    setPendingImageFile(file)
    setPendingImagePreview(URL.createObjectURL(file))
    setBackgroundCleared(false)
  }

  function useMapRadarInstead() {
    setPendingImageFile(null)
    setPendingImagePreview(null)
    setBackgroundCleared(true)
  }

  const backgroundSrc =
    pendingImagePreview ??
    (backgroundCleared ? null : board?.backgroundImageUrl) ??
    `/maps/${mapName.toLowerCase()}.webp`

  function handleUndo() {
    setStrokes((current) => current.slice(0, -1))
  }

  async function handleClear() {
    if (
      strokes.length > 0 &&
      !(await confirmAction({
        title: 'Wyczyścić cały rysunek?',
        message: 'Wszystkie kreski znikną.',
        confirmLabel: 'Wyczyść',
      }))
    )
      return
    setStrokes([])
  }

  async function handleSave() {
    setUploadError(false)

    try {
      // Defaults to the board's current key unchanged; only a clear or a fresh upload actually changes it.
      let backgroundImageObjectKey: string | null = board?.backgroundImageObjectKey ?? null
      if (backgroundCleared) backgroundImageObjectKey = null
      if (pendingImageFile)
        backgroundImageObjectKey = await analysisBoardsApi.uploadBackgroundImage(pendingImageFile)

      const strokesJson = JSON.stringify(strokes)

      if (board) {
        await updateBoard.mutateAsync({
          boardId: board.id,
          payload: { title, backgroundImageObjectKey, strokesJson },
        })
      } else {
        await createBoard.mutateAsync({ mapName, title, backgroundImageObjectKey, strokesJson })
      }

      onClose()
    } catch {
      setUploadError(true)
    }
  }

  if (!isEditing) {
    return (
      <div className="flex flex-col gap-3">
        <BoardCanvas backgroundSrc={backgroundSrc} strokes={strokes} className="block h-auto w-full" />
        <div className="flex flex-wrap items-center gap-3">
          <Button onClick={() => setIsEditing(true)}>Edytuj</Button>
          <p className="text-xs text-text-subtle">Wygodniej edytować na komputerze.</p>
        </div>
      </div>
    )
  }

  const hasCustomBackground = pendingImagePreview || (board?.backgroundImageUrl && !backgroundCleared)

  return (
    <div className="flex flex-col gap-3">
      <div className="grid gap-3 sm:grid-cols-[1fr_12rem]">
        <Field label="Tytuł tablicy">
          {(control) => (
            <Input {...control} required value={title} onChange={(event) => setTitle(event.target.value)} />
          )}
        </Field>
        {!board && (
          <Field label="Mapa">
            {(control) => (
              <Select
                {...control}
                value={mapName}
                onChange={(event) => setMapName(event.target.value as MapName)}
              >
                {mapNames.map((map) => (
                  <option key={map} value={map}>
                    {map}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        )}
      </div>

      <BoardToolbar
        color={color}
        onColorChange={setColor}
        width={width}
        onWidthChange={setWidth}
        hasStrokes={strokes.length > 0}
        onUndo={handleUndo}
        onClear={handleClear}
        onPickImage={applyPendingImage}
        onUseMap={hasCustomBackground ? useMapRadarInstead : undefined}
      />

      <BoardCanvas
        backgroundSrc={backgroundSrc}
        strokes={strokes}
        onStrokeComplete={(stroke) => setStrokes((current) => [...current, stroke])}
        currentColor={color}
        currentWidth={width}
      />

      {uploadError && <p className="text-sm text-danger-400">Nie udało się zapisać tablicy.</p>}

      <div className="flex flex-wrap gap-2">
        <Button isLoading={isSaving} disabled={title.trim() === ''} onClick={handleSave}>
          Zapisz
        </Button>
        <Button variant="secondary" onClick={onClose}>
          Anuluj
        </Button>
      </div>
    </div>
  )
}
