import { Input, Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { OpponentNote } from '../../../services/opponentsApi'
import { useAddOpponentNote, useUpdateOpponentNote } from '../hooks/useOpponents'
import { OpponentNameInput } from './OpponentNameInput'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

const inputClass =
  'min-h-11 w-full rounded-lg border border-control-border bg-surface-raised px-3 text-base text-text lg:text-sm'

interface OpponentNoteFormProps {
  /** Note being edited; omitted when adding a new one. */
  note?: OpponentNote
  /** Pre-filled opponent for a new note (e.g. when adding from that opponent's profile). */
  defaultOpponentName?: string
  /** Called after a successful save — e.g. to close the hosting modal. */
  onDone?: () => void
}

/** Coach/Manager-only form for adding or editing a scouting note about an opponent. */
export function OpponentNoteForm({ note, defaultOpponentName, onDone }: OpponentNoteFormProps) {
  const [opponentName, setOpponentName] = useState(note?.opponentName ?? defaultOpponentName ?? '')
  const [content, setContent] = useState(note?.content ?? '')
  const [materialUrl, setMaterialUrl] = useState(note?.materialUrl ?? '')
  const addNote = useAddOpponentNote()
  const updateNote = useUpdateOpponentNote()
  const mutation = note ? updateNote : addNote
  useUnsavedWork(
    opponentName !== (note?.opponentName ?? defaultOpponentName ?? '') ||
      content !== (note?.content ?? '') ||
      materialUrl !== (note?.materialUrl ?? ''),
  )

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const payload = { opponentName, content, materialUrl: materialUrl || undefined }
    const options = { onSuccess: () => onDone?.() }

    if (note) {
      updateNote.mutate({ noteId: note.id, payload }, options)
    } else {
      addNote.mutate(payload, options)
    }
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <OpponentNameInput required value={opponentName} onChange={setOpponentName} className={inputClass} />

      <Textarea
        aria-label="Notatka (styl gry, tendencje, słabe strony...)"
        required
        rows={5}
        placeholder="Notatka (styl gry, tendencje, słabe strony...)"
        value={content}
        onChange={(event) => setContent(event.target.value)}
      />

      <Input
        aria-label="Link do materiału/demki (opcjonalnie)"
        type="url"
        placeholder="Link do materiału/demki (opcjonalnie)"
        value={materialUrl}
        onChange={(event) => setMaterialUrl(event.target.value)}
      />

      {mutation.isError && <p className="text-sm text-danger-400">Nie udało się zapisać notatki.</p>}

      <Button type="submit" disabled={mutation.isPending}>
        {mutation.isPending ? 'Zapisywanie…' : note ? 'Zapisz zmiany' : 'Dodaj notatkę'}
      </Button>
    </form>
  )
}
