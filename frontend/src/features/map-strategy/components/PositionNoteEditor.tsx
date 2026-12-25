import { useState } from 'react'
import type { MapPosition } from '../../../services/mapStrategyApi'

interface PositionNoteEditorProps {
  position: MapPosition
  onSave: (note: string | null) => void
  /** Clears the note and offers a way to undo it — handled by the parent so the undo option survives this editor closing. */
  onDelete: () => void
  onClose: () => void
  isSaving: boolean
}

/** Small inline form for the instruction note on one pin — what to do/play at that spot. Saving closes the editor right away. */
export function PositionNoteEditor({
  position,
  onSave,
  onDelete,
  onClose,
  isSaving,
}: PositionNoteEditorProps) {
  const [note, setNote] = useState(position.note ?? '')
  const name = position.inGameNickname ?? position.displayName

  return (
    <div className="flex flex-col gap-2 rounded-md border border-surface-border bg-surface-page p-3">
      <div className="flex items-center justify-between">
        <p className="text-xs text-text-muted">Notatka dla: {name}</p>
        <button type="button" onClick={onClose} className="text-xs text-text-subtle hover:text-text-muted">
          Zamknij
        </button>
      </div>

      <textarea
        maxLength={300}
        rows={2}
        placeholder="Co robić na tej pozycji…"
        value={note}
        onChange={(event) => setNote(event.target.value)}
        className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
      />

      <div className="flex gap-2">
        <button
          type="button"
          disabled={isSaving}
          onClick={() => {
            onSave(note.trim() === '' ? null : note.trim())
            onClose()
          }}
          className="self-start rounded-md bg-primary-500 px-3 py-1.5 text-xs font-medium text-primary-950 transition hover:bg-primary-400 disabled:opacity-50"
        >
          Zapisz notatkę
        </button>
        {position.note && (
          <button
            type="button"
            disabled={isSaving}
            onClick={onDelete}
            className="rounded-md border border-surface-border px-3 py-1.5 text-xs text-text-muted transition hover:border-control-border disabled:opacity-50"
          >
            Usuń notatkę
          </button>
        )}
      </div>
    </div>
  )
}
