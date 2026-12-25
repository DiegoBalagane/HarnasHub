import { useState } from 'react'
import type { MapName } from '../../../services/nadesApi'
import { useNades } from '../../nades/hooks/useNades'
import { grenadeTypeLabels } from '../../nades/labels'

interface TacticPointEditorProps {
  displayNumber: number
  mapName: MapName
  description: string
  nadeEntryId: string | null
  canEdit: boolean
  onChange: (changes: { description: string | null; nadeEntryId: string | null }) => void
  onRemove: () => void
  onClose: () => void
}

/** Inline editor for one numbered radar point — a short instruction plus an optional link to a saved nade lineup. */
export function TacticPointEditor({
  displayNumber,
  mapName,
  description,
  nadeEntryId,
  canEdit,
  onChange,
  onRemove,
  onClose,
}: TacticPointEditorProps) {
  const [text, setText] = useState(description)
  const [selectedNadeId, setSelectedNadeId] = useState(nadeEntryId ?? '')
  const { data: nades } = useNades({ mapName })

  function handleSave() {
    onChange({ description: text.trim() === '' ? null : text.trim(), nadeEntryId: selectedNadeId || null })
    onClose()
  }

  return (
    <div className="flex flex-col gap-2 rounded-md border border-surface-border bg-surface-page p-3">
      <div className="flex items-center justify-between">
        <p className="text-xs text-text-muted">Punkt {displayNumber}</p>
        <button type="button" onClick={onClose} className="text-xs text-text-subtle hover:text-text-muted">
          Zamknij
        </button>
      </div>

      <textarea
        maxLength={300}
        rows={2}
        readOnly={!canEdit}
        placeholder="Co robić w tym miejscu…"
        value={text}
        onChange={(event) => setText(event.target.value)}
        className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
      />

      {canEdit ? (
        <select
          value={selectedNadeId}
          onChange={(event) => setSelectedNadeId(event.target.value)}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        >
          <option value="">Bez podpiętego granatu</option>
          {nades?.map((nade) => (
            <option key={nade.id} value={nade.id}>
              {grenadeTypeLabels[nade.type]} — {nade.title}
            </option>
          ))}
        </select>
      ) : (
        nadeEntryId &&
        nades?.find((nade) => nade.id === nadeEntryId) && (
          <p className="text-xs text-text-subtle">
            Granat: {nades.find((nade) => nade.id === nadeEntryId)!.title}
          </p>
        )
      )}

      {canEdit && (
        <div className="flex gap-2">
          <button
            type="button"
            onClick={handleSave}
            className="self-start rounded-md bg-primary-500 px-3 py-1.5 text-xs font-medium text-primary-950 transition hover:bg-primary-400"
          >
            Zapisz punkt
          </button>
          <button
            type="button"
            onClick={onRemove}
            className="rounded-md border border-surface-border px-3 py-1.5 text-xs text-text-muted transition hover:border-danger-500 hover:text-danger-400"
          >
            Usuń punkt
          </button>
        </div>
      )}
    </div>
  )
}
