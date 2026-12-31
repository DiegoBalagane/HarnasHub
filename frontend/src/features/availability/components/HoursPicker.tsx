import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { TimeRangePicker } from '../../../components/ui/DateTimePicker'
import { Checkbox } from '../../../components/ui/Toggle'
import { quickRanges, rememberedRange, rememberRange, sameRange, type HourRange, type Hours } from '../hours'
import { shortHour } from '../weekModel'

interface HoursPickerProps {
  /** Hours already saved for the day; null when it is not saved as available. */
  saved: Hours | null
  /** Shows that nothing is stored yet (or that the shown hours differ from the stored ones). */
  showStatus?: boolean
  onSave: (hours: Hours) => void
  disabled?: boolean
}

/**
 * The second half of "Dostępny": ready-made ranges and "Cały dzień" save at once, own hours save with the button.
 * Nothing is stored until one of them is used.
 */
export function HoursPicker({ saved, showStatus = true, onSave, disabled }: HoursPickerProps) {
  const [fullDay, setFullDay] = useState(saved === 'fullDay')
  const [range, setRange] = useState<HourRange>(() =>
    saved !== null && saved !== 'fullDay' ? saved : rememberedRange(),
  )
  const [error, setError] = useState<string | null>(null)

  const unsaved = saved === null || (saved === 'fullDay' ? !fullDay : fullDay || !sameRange(saved, range))

  function saveRange(next: HourRange) {
    setFullDay(false)
    setRange(next)
    if (next.from >= next.to) {
      setError('Godzina od musi być wcześniejsza niż godzina do.')
      return
    }
    setError(null)
    rememberRange(next)
    onSave({ from: next.from, to: next.to })
  }

  return (
    <div className="flex min-w-0 flex-col gap-2">
      {showStatus && unsaved && (
        <p role="status" className="text-sm font-medium text-warning-300">
          Niezapisane: wybierz godziny albo „Cały dzień”.
        </p>
      )}

      <div role="group" aria-label="Gotowe godziny" className="grid auto-cols-fr grid-flow-col gap-2">
        {quickRanges().map((quick) => {
          const active = saved !== null && saved !== 'fullDay' && sameRange(saved, quick)
          return (
            <Button
              key={`${quick.from}-${quick.to}`}
              variant="secondary"
              aria-pressed={active}
              disabled={disabled}
              className={`min-w-0 px-1! whitespace-nowrap ${active ? 'border-warning-400 bg-warning-500/20 text-warning-300' : ''}`}
              onClick={() => saveRange(quick)}
            >
              {shortHour(quick.from)}–{shortHour(quick.to)}
            </Button>
          )
        })}
      </div>

      <Checkbox
        label="Cały dzień"
        checked={fullDay}
        disabled={disabled}
        onChange={(event) => {
          setFullDay(event.target.checked)
          setError(null)
          if (event.target.checked) onSave('fullDay')
        }}
      />

      {!fullDay && (
        <>
          <TimeRangePicker
            from={range.from}
            to={range.to}
            onChange={setRange}
            className="[&>button]:min-h-11"
          />
          <Button disabled={disabled} className="whitespace-nowrap" onClick={() => saveRange(range)}>
            Zapisz godziny
          </Button>
        </>
      )}

      {error !== null && (
        <p role="alert" className="text-sm text-danger-400">
          {error}
        </p>
      )}
    </div>
  )
}
