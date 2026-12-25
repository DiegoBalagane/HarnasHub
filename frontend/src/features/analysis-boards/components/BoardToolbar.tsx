import { Button } from '../../../components/ui/Button'
import { touchExtension, buttonBase, variantClasses } from '../../../components/ui/buttonStyles'

import { brushColors } from '../canvas/brushColors'

interface BoardToolbarProps {
  color: string
  onColorChange: (color: string) => void
  width: number
  onWidthChange: (width: number) => void
  hasStrokes: boolean
  onUndo: () => void
  onClear: () => void
  onPickImage: (file: Blob) => void
  /** Present when a custom background can be swapped back for the map radar. */
  onUseMap?: () => void
}

/** Pen colour and thickness, undo, clear and background controls of the board editor. */
export function BoardToolbar(props: BoardToolbarProps) {
  return (
    <div className="flex flex-wrap items-center gap-3 rounded-xl bg-surface-raised p-2">
      <div className="flex flex-wrap items-center" role="group" aria-label="Kolor pisaka">
        {brushColors.map((option) => (
          <button
            key={option}
            type="button"
            aria-label={`Kolor ${option}`}
            aria-pressed={props.color === option}
            onClick={() => props.onColorChange(option)}
            className="flex h-11 w-11 items-center justify-center lg:h-9 lg:w-9"
          >
            <span
              style={{ backgroundColor: option }}
              className={`h-6 w-6 rounded-full border-2 ${props.color === option ? 'border-text' : 'border-control-border'}`}
            />
          </button>
        ))}
        <input
          type="color"
          value={props.color}
          onChange={(event) => props.onColorChange(event.target.value)}
          aria-label="Własny kolor"
          className="h-11 w-11 cursor-pointer rounded bg-transparent lg:h-9 lg:w-9"
        />
      </div>

      <label className="flex min-h-11 items-center gap-2 text-xs text-text-muted">
        Grubość
        <input
          type="range"
          min={2}
          max={30}
          value={props.width}
          onChange={(event) => props.onWidthChange(Number(event.target.value))}
          className="w-24"
        />
      </label>

      <Button variant="secondary" size="sm" disabled={!props.hasStrokes} onClick={props.onUndo}>
        ↶ Cofnij
      </Button>
      <Button variant="secondary" size="sm" disabled={!props.hasStrokes} onClick={props.onClear}>
        Wyczyść
      </Button>
      <label
        className={`${buttonBase} ${variantClasses.secondary} ${touchExtension} min-h-9 cursor-pointer px-3 text-xs focus-within:outline-2`}
      >
        + Wgraj obraz
        <input
          type="file"
          accept="image/*"
          onChange={(event) => {
            const file = event.target.files?.[0]
            if (file) props.onPickImage(file)
          }}
          className="sr-only"
        />
      </label>
      {props.onUseMap && (
        <Button variant="secondary" size="sm" onClick={props.onUseMap}>
          Użyj mapy
        </Button>
      )}
      <span className="text-xs text-text-subtle">albo wklej zrzut ekranu (Ctrl+V)</span>
    </div>
  )
}
