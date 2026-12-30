import { memo, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { ApiError } from '../../../services/apiClient'
import { useAddPlayerStat } from '../hooks/useStats'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

const statFields = [
  { key: 'kills', label: 'K', required: true },
  { key: 'deaths', label: 'D', required: true },
  { key: 'assists', label: 'A' },
  { key: 'adr', label: 'ADR', step: 'any' },
  { key: 'headshotPercentage', label: 'HS%', step: 'any', max: 100 },
  { key: 'rating', label: 'Ocena HarnasHub', step: '0.01' },
] as const

type Values = Record<(typeof statFields)[number]['key'], string>

const empty: Values = { kills: '', deaths: '', assists: '', adr: '', headshotPercentage: '', rating: '' }

interface ManualStatFormProps {
  matchResultId: string
  /** Roster members without a stat line in this match. */
  players: readonly { id: string; displayName: string }[]
}

/** Coach/Manager fallback for typing one player's stat line when there is no demo. */
export const ManualStatForm = memo(function ManualStatForm({ matchResultId, players }: ManualStatFormProps) {
  const [userId, setUserId] = useState('')
  const [values, setValues] = useState(empty)
  const addStat = useAddPlayerStat(matchResultId)
  useUnsavedWork(userId !== '' || JSON.stringify(values) !== JSON.stringify(empty))

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    addStat.mutate(
      {
        userId,
        kills: Number(values.kills),
        deaths: Number(values.deaths),
        assists: Number(values.assists) || 0,
        adr: Number(values.adr) || 0,
        headshotPercentage: Number(values.headshotPercentage) || 0,
        rating: Number(values.rating) || 0,
      },
      {
        onSuccess: () => {
          setUserId('')
          setValues(empty)
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <Field label="Gracz">
        {(control) => (
          <Select {...control} required value={userId} onChange={(event) => setUserId(event.target.value)}>
            <option value="" disabled>
              Wybierz gracza
            </option>
            {players.map((member) => (
              <option key={member.id} value={member.id}>
                {member.displayName}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <div className="grid grid-cols-3 gap-2">
        {statFields.map((field) => (
          <Field key={field.key} label={field.label}>
            {(control) => (
              <Input
                {...control}
                type="number"
                inputMode="decimal"
                min={0}
                max={'max' in field ? field.max : undefined}
                step={'step' in field ? field.step : undefined}
                required={'required' in field}
                value={values[field.key]}
                onChange={(event) =>
                  setValues((current) => ({ ...current, [field.key]: event.target.value }))
                }
              />
            )}
          </Field>
        ))}
      </div>
      {addStat.isError && (
        <p role="alert" className="text-sm text-danger-400">
          {addStat.error instanceof ApiError ? addStat.error.message : 'Nie udało się dodać statystyk.'}
        </p>
      )}
      <Button type="submit" variant="secondary" className="self-start" isLoading={addStat.isPending}>
        Dodaj
      </Button>
    </form>
  )
})
