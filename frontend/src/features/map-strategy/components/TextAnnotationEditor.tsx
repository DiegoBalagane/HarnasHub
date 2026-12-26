import { Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MapTextAnnotation } from '../../../services/mapStrategyApi'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface TextAnnotationEditorProps {
  annotation: MapTextAnnotation
  onSave: (text: string, color: string, fontSizePx: number) => void
  onDelete: () => void
  onClose: () => void
  isSaving: boolean
}

/** Inline form for one map text annotation's content, color, and font size. Saving closes the editor right away. */
export function TextAnnotationEditor({
  annotation,
  onSave,
  onDelete,
  onClose,
  isSaving,
}: TextAnnotationEditorProps) {
  const [text, setText] = useState(annotation.text)
  const [color, setColor] = useState(annotation.color)
  const [fontSizePx, setFontSizePx] = useState(annotation.fontSizePx)
  useUnsavedWork(
    text !== annotation.text || color !== annotation.color || fontSizePx !== annotation.fontSizePx,
  )

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-card p-3">
      <div className="flex items-center justify-between">
        <p className="text-xs text-text-muted">Notatka na mapie</p>
        <Button variant="ghost" type="button" onClick={onClose}>
          Zamknij
        </Button>
      </div>

      <Textarea
        aria-label="Treść notatki…"
        maxLength={200}
        rows={2}
        placeholder="Treść notatki…"
        value={text}
        onChange={(event) => setText(event.target.value)}
      />

      <div className="flex items-center gap-4">
        <label className="flex items-center gap-2 text-xs text-text-muted">
          Kolor
          <input
            type="color"
            value={color}
            onChange={(event) => setColor(event.target.value)}
            className="h-7 w-10 cursor-pointer rounded border border-surface-border bg-surface-card"
          />
        </label>

        <label className="flex flex-1 items-center gap-2 text-xs text-text-muted">
          Rozmiar
          <input
            type="range"
            min={10}
            max={40}
            value={fontSizePx}
            onChange={(event) => setFontSizePx(Number(event.target.value))}
            className="flex-1"
          />
          <span className="w-8 text-right text-text-muted">{fontSizePx}</span>
        </label>
      </div>

      <p style={{ color, fontSize: `${fontSizePx}px` }} className="truncate font-semibold">
        {text || 'Podgląd…'}
      </p>

      <div className="flex gap-2">
        <Button
          type="button"
          disabled={isSaving || text.trim() === ''}
          onClick={() => {
            onSave(text.trim(), color, fontSizePx)
            onClose()
          }}
        >
          Zapisz
        </Button>
        <Button variant="secondary" type="button" disabled={isSaving} onClick={onDelete}>
          Usuń notatkę
        </Button>
      </div>
    </div>
  )
}
