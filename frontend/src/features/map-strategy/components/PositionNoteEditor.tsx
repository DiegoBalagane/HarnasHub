import { Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapPosition } from '../../../services/mapStrategyApi'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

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
  useUnsavedWork(note.trim() !== (position.note ?? '').trim())
  const name = position.inGameNickname ?? position.displayName

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-card p-3">
      <div className="flex items-center justify-between">
        <p className="text-xs text-text-muted">Notatka dla: {name}</p>
        <Button variant="ghost" type="button" onClick={onClose}>
          Zamknij
        </Button>
      </div>

      <Textarea
        aria-label="Co robić na tej pozycji…"
        maxLength={300}
        rows={2}
        placeholder="Co robić na tej pozycji…"
        value={note}
        onChange={(event) => setNote(event.target.value)}
      />

      <div className="flex gap-2">
        <Button
          type="button"
          disabled={isSaving}
          onClick={() => {
            onSave(note.trim() === '' ? null : note.trim())
            onClose()
          }}
        >
          Zapisz notatkę
        </Button>
        {position.note && (
          <Button variant="secondary" type="button" disabled={isSaving} onClick={onDelete}>
            Usuń notatkę
          </Button>
        )}
      </div>
    </div>
  )
}
