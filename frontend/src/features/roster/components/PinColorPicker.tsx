import type { PinColor } from '../../../services/rosterApi'
import { pinColorLabels, pinColorSwatch, pinColors } from '../labels'
import { Icon } from '../../../components/ui/Icon'

interface PinColorPickerProps {
  value: PinColor | null
  onChange: (color: PinColor | null) => void
  disabled?: boolean
  size?: 'sm' | 'md'
}

/** Renders the pin-colour swatches plus a clear button; shared by the self-service settings and the Manager's per-member picker. */
export function PinColorPicker({ value, onChange, disabled, size = 'md' }: PinColorPickerProps) {
  const dimension = size === 'sm' ? 'h-5 w-5' : 'h-8 w-8'

  return (
    <div className="flex flex-wrap items-center gap-1.5">
      {pinColors.map((color) => (
        <button
          key={color}
          type="button"
          title={pinColorLabels[color]}
          aria-label={pinColorLabels[color]}
          disabled={disabled}
          onClick={() => onChange(color)}
          className={`${dimension} rounded-full ${pinColorSwatch[color]} transition disabled:opacity-50 ${
            value === color ? 'ring-2 ring-white ring-offset-2 ring-offset-neutral-950' : ''
          }`}
        />
      ))}

      {/* Always rendered (hidden when there's nothing to clear) so rows with and without a colour line up. */}
      <button
        type="button"
        title="Usuń kolor"
        aria-label="Usuń kolor"
        aria-hidden={!value}
        tabIndex={value ? 0 : -1}
        disabled={disabled || !value}
        onClick={() => onChange(null)}
        className={`text-xs text-text-subtle transition hover:text-text-muted disabled:opacity-50 ${value ? '' : 'invisible'}`}
      >
        <Icon name="close" className="h-4 w-4" />
      </button>
    </div>
  )
}
