interface ImportanceSelectProps {
  value: number | null
  onChange: (value: number | null) => void
}

/** Optional importance of a conclusion, 1 (minor) to 3 (key). */
export function ImportanceSelect({ value, onChange }: ImportanceSelectProps) {
  return (
    <select
      aria-label="Ważność"
      value={value ?? ''}
      onChange={(event) => onChange(event.target.value ? Number(event.target.value) : null)}
      className="rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs"
    >
      <option value="">ważność: —</option>
      <option value="1">1 – drobna</option>
      <option value="2">2 – istotna</option>
      <option value="3">3 – kluczowa</option>
    </select>
  )
}
