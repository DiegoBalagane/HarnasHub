import { Checkbox } from '../../../components/ui/Toggle'
import { Input } from '../../../components/ui/Input'
import { Field } from '../../../components/ui/Field'
import { repeatDays, type RepeatSettings } from '../repeat'

interface RepeatFieldsProps {
  value: RepeatSettings
  onChange: (value: RepeatSettings) => void
  /** Weekday of the chosen start, ticked when repeating is switched on. */
  startDay: number
}

/** "Powtarzaj co tydzień": the weekdays and the number of weeks of a series. */
export function RepeatFields({ value, onChange, startDay }: RepeatFieldsProps) {
  const toggleDay = (day: number) =>
    onChange({
      ...value,
      days: value.days.includes(day) ? value.days.filter((other) => other !== day) : [...value.days, day],
    })

  return (
    <fieldset className="flex flex-col gap-2">
      <Checkbox
        label="Powtarzaj co tydzień"
        checked={value.days.length > 0}
        onChange={() => onChange({ ...value, days: value.days.length > 0 ? [] : [startDay] })}
      />
      {value.days.length > 0 && (
        <>
          <div role="group" aria-label="Dni tygodnia" className="flex flex-wrap gap-2">
            {repeatDays.map(({ day, label }) => (
              <button
                key={day}
                type="button"
                aria-pressed={value.days.includes(day)}
                onClick={() => toggleDay(day)}
                className={`min-h-11 min-w-11 rounded-lg border px-2 text-sm ${
                  value.days.includes(day)
                    ? 'border-primary-300 bg-surface-raised font-medium text-text'
                    : 'border-surface-border text-text-muted'
                }`}
              >
                {label}
              </button>
            ))}
          </div>
          <Field label="Przez ile tygodni" className="max-w-40">
            {(control) => (
              <Input
                {...control}
                type="number"
                min={2}
                max={16}
                required
                value={value.weeks}
                onChange={(event) => onChange({ ...value, weeks: Number(event.target.value) })}
              />
            )}
          </Field>
        </>
      )}
    </fieldset>
  )
}
