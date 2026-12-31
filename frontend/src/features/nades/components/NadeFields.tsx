import { Field } from '../../../components/ui/Field'
import { Input, Select, Textarea } from '../../../components/ui/Input'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { mapSideLabels, mapSides } from '../../map-strategy/labels'
import type { NadeFormValues } from '../nadeForm'
import { grenadeTypeLabels, grenadeTypes } from '../labels'
import { ThrowPicker } from './ThrowPicker'

const sideOptions = mapSides.map((side) => ({ id: side, label: mapSideLabels[side] }))

interface NadeFieldsProps {
  /** Map whose radar the throw is marked on. */
  mapName: MapName
  values: NadeFormValues
  onChange: (changes: Partial<NadeFormValues>) => void
  disabled?: boolean
}

/** Fields shared by adding and editing a nade entry. */
export function NadeFields({ mapName, values, onChange, disabled }: NadeFieldsProps) {
  return (
    <>
      <SegmentedControl<NadeFormValues['side']>
        label="Strona"
        options={sideOptions}
        value={values.side}
        onChange={(side) => onChange({ side })}
        className="self-start"
      />

      <Field label="Typ granatu">
        {(control) => (
          <Select
            {...control}
            value={values.type}
            onChange={(event) => onChange({ type: event.target.value as GrenadeType })}
          >
            {grenadeTypes.map((type) => (
              <option key={type} value={type}>
                {grenadeTypeLabels[type]}
              </option>
            ))}
          </Select>
        )}
      </Field>

      <section
        aria-label="Pozycja na mapie"
        className="flex flex-col gap-2 rounded-lg border border-surface-border p-3"
      >
        <div>
          <h3 className="text-sm font-medium text-text">Pozycja na mapie (opcjonalnie)</h3>
          <p className="text-xs text-text-muted">
            Zaznacz, skąd i dokąd leci: drużyna zobaczy tor lotu, a nazwa powstanie sama.
          </p>
        </div>
        <ThrowPicker
          mapName={mapName}
          type={values.type}
          value={values.points}
          onChange={(points) => onChange({ points })}
          disabled={disabled}
        />
      </section>

      <Field
        label="Własna nazwa (opcjonalnie)"
        hint="Puste pole: nazwa powstanie z typu i miejsc na mapie, np. „Dymna: T Spawn → Mid”."
      >
        {(control) => (
          <Input
            {...control}
            maxLength={100}
            value={values.title}
            onChange={(event) => onChange({ title: event.target.value })}
          />
        )}
      </Field>

      <Input
        aria-label="Link do YouTube (opcjonalnie)"
        placeholder="Link do YouTube (opcjonalnie)"
        value={values.youtubeUrl}
        onChange={(event) => onChange({ youtubeUrl: event.target.value })}
      />

      <Textarea
        aria-label="Opis pozycji (opcjonalnie)"
        placeholder="Opis pozycji (opcjonalnie)"
        value={values.description}
        onChange={(event) => onChange({ description: event.target.value })}
      />
    </>
  )
}
