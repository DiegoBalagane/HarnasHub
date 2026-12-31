import type { PinColor } from '../../../services/rosterApi'
import { pinColorLabels, pinColorSwatch, pinColors } from '../labels'
import { Icon } from '../../../components/ui/Icon'

interface PinColorPickerProps {
  value: PinColor | null
  onChange: (color: PinColor | null) => void
  disabled?: boolean
  size?: 'sm' | 'md'
}

/** Pin-colour swatches plus a clear button; the chosen one carries a check mark, so colour is not the only cue. */
export function PinColorPicker({ value, onChange, disabled, size = 'md' }: PinColorPickerProps) {
  const dimension = size === 'sm' ? 'h-6 w-6' : 'h-11 w-11'

  return (
    <div className="flex flex-wrap items-center gap-2">
      {pinColors.map((color) => (
        <button
          key={color}
          type="button"
          title={pinColorLabels[color]}
          aria-label={pinColorLabels[color]}
          aria-pressed={value === color}
          disabled={disabled}
          onClick={() => onChange(color)}
          className={`${dimension} flex items-center justify-center rounded-full ${pinColorSwatch[color]} disabled:opacity-50 ${
            value === color ? 'ring-2 ring-text ring-offset-2 ring-offset-surface-card' : ''
          }`}
        >
          {value === color && <Icon name="check" className="h-4 w-4 text-surface-page" />}
        </button>
      ))}

      {/* Always rendered (hidden when there is nothing to clear) so rows with and without a colour line up. */}
      <button
        type="button"
        title={size === 'sm' ? 'Usuń kolor' : undefined}
        aria-label={size === 'sm' ? 'Usuń kolor' : undefined}
        aria-hidden={!value}
        tabIndex={value ? 0 : -1}
        disabled={disabled || !value}
        onClick={() => onChange(null)}
        className={`text-text-muted hover:text-text disabled:opacity-50 ${
          size === 'sm'
            ? 'flex h-6 w-6 items-center justify-center rounded-full'
            : 'min-h-11 rounded-lg border border-control-border px-3 text-sm'
        } ${value ? '' : 'invisible'}`}
      >
        {size === 'sm' ? <Icon name="close" className="h-4 w-4" /> : 'Bez koloru'}
      </button>
    </div>
  )
}
