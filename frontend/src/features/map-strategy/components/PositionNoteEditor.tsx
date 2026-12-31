import { Input, Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapPosition } from '../../../services/mapStrategyApi'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface PositionNoteEditorProps {
  position: MapPosition
  onSave: (label: string | null, note: string | null) => void
  /** Clears the note (the name of the spot stays) and offers a way to undo it — handled by the parent so the undo option
   * survives this editor closing. */
  onDelete: () => void
  onClose: () => void
  isSaving: boolean
}

/** Small inline form for one pin: the name of the spot and what to do there. Saving closes the editor right away. */
export function PositionNoteEditor({
  position,
  onSave,
  onDelete,
  onClose,
  isSaving,
}: PositionNoteEditorProps) {
  const [label, setLabel] = useState(position.label ?? '')
  const [note, setNote] = useState(position.note ?? '')
  useUnsavedWork(
    label.trim() !== (position.label ?? '').trim() || note.trim() !== (position.note ?? '').trim(),
  )
  const name = position.inGameNickname ?? position.displayName

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-card p-3">
      <div className="flex items-center justify-between">
        <p className="text-xs text-text-muted">Pozycja: {name}</p>
        <Button variant="ghost" type="button" onClick={onClose}>
          Zamknij
        </Button>
      </div>

      <Input
        aria-label="Nazwa miejsca"
        maxLength={50}
        placeholder="Nazwa miejsca, np. „Kotwica B”"
        value={label}
        onChange={(event) => setLabel(event.target.value)}
      />

      <Textarea
        aria-label="Co robić"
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
            onSave(label.trim() || null, note.trim() || null)
            onClose()
          }}
        >
          Zapisz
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
