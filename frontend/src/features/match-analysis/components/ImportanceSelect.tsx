import { Select } from '../../../components/ui/Input'
interface ImportanceSelectProps {
  value: number | null
  onChange: (value: number | null) => void
}

/** Optional importance of a conclusion, 1 (minor) to 3 (key). */
export function ImportanceSelect({ value, onChange }: ImportanceSelectProps) {
  return (
    <Select
      aria-label="Ważność"
      value={value ?? ''}
      onChange={(event) => onChange(event.target.value ? Number(event.target.value) : null)}
    >
      <option value="">ważność: —</option>
      <option value="1">1 – drobna</option>
      <option value="2">2 – istotna</option>
      <option value="3">3 – kluczowa</option>
    </Select>
  )
}
