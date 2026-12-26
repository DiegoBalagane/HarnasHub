import { Input, Select, Textarea } from '../../../components/ui/Input'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { GrenadeType } from '../../../services/nadesApi'
import { mapSideLabels, mapSides } from '../../map-strategy/labels'
import type { NadeFormValues } from '../nadeForm'
import { grenadeTypeLabels, grenadeTypes } from '../labels'

const sideOptions = mapSides.map((side) => ({ id: side, label: mapSideLabels[side] }))

interface NadeFieldsProps {
  values: NadeFormValues
  onChange: (changes: Partial<NadeFormValues>) => void
}

/** Fields shared by adding and editing a nade entry. */
export function NadeFields({ values, onChange }: NadeFieldsProps) {
  return (
    <>
      <SegmentedControl<NadeFormValues['side']>
        label="Strona"
        options={sideOptions}
        value={values.side}
        onChange={(side) => onChange({ side })}
        className="self-start"
      />

      <div className="grid gap-3 sm:grid-cols-2">
        <Select
          aria-label="Typ granatu"
          value={values.type}
          onChange={(event) => onChange({ type: event.target.value as GrenadeType })}
        >
          {grenadeTypes.map((type) => (
            <option key={type} value={type}>
              {grenadeTypeLabels[type]}
            </option>
          ))}
        </Select>

        <Input
          aria-label="Nazwa pozycji (np. Mid smoke z T spawn)"
          required
          maxLength={100}
          placeholder="Nazwa pozycji (np. Mid smoke z T spawn)"
          value={values.title}
          onChange={(event) => onChange({ title: event.target.value })}
        />
      </div>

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
