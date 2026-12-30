import { useState } from 'react'
import { Field } from '../../../../components/ui/Field'
import { Input } from '../../../../components/ui/Input'
import { formatRoundTime, parseRoundTime } from '../import/demoImport'

interface RoundTimeFieldProps {
  label: string
  value: number | null
  onChange: (second: number | null) => void
}

/** A time since the start of the round, typed as "0:48"; empty means unknown. */
export function RoundTimeField({ label, value, onChange }: RoundTimeFieldProps) {
  const format = (second: number | null) => (second === null ? '' : formatRoundTime(second))
  const [text, setText] = useState(() => format(value))
  const [shown, setShown] = useState(value)
  // Refilled when the value changes from outside, not while it is being typed.
  if (value !== shown) {
    setShown(value)
    if (parseRoundTime(text) !== (value === null ? null : Math.floor(value))) setText(format(value))
  }

  const isInvalid = text.trim() !== '' && parseRoundTime(text) === null

  return (
    <Field label={label} error={isInvalid ? 'Wpisz czas jak 0:48, najwyżej 3:20.' : undefined}>
      {(control) => (
        <Input
          {...control}
          inputMode="numeric"
          placeholder="0:48"
          value={text}
          onChange={(event) => {
            const next = event.target.value
            setText(next)
            if (next.trim() === '') onChange(null)
            else {
              const seconds = parseRoundTime(next)
              if (seconds !== null) onChange(seconds)
            }
          }}
          onBlur={() => setText(format(value))}
        />
      )}
    </Field>
  )
}
