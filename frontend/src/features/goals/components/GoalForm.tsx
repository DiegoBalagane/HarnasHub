import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import type { GoalMetric } from '../../../services/goalsApi'
import { useSetGoal } from '../hooks/useGoals'
import { goalMetricLabels } from '../labels'

/** Sets the goal of one statistic; setting it again replaces it. */
export function GoalForm({ userId }: { userId: string | null }) {
  const [metric, setMetric] = useState<GoalMetric>('Kast')
  const [target, setTarget] = useState('')
  const [matches, setMatches] = useState('5')
  const setGoal = useSetGoal()

  function submit(event: React.FormEvent) {
    event.preventDefault()
    setGoal.mutate(
      { userId, metric, target: Number(target), matches: Number(matches) },
      { onSuccess: () => setTarget('') },
    )
  }

  return (
    <form onSubmit={submit} className="flex flex-wrap items-end gap-2">
      <Field label="Statystyka">
        {(control) => (
          <Select {...control} value={metric} onChange={(e) => setMetric(e.target.value as GoalMetric)}>
            {Object.entries(goalMetricLabels).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <Field label="Co najmniej" className="max-w-28">
        {(control) => (
          <Input
            {...control}
            type="number"
            step="0.01"
            min={0.01}
            max={300}
            required
            value={target}
            onChange={(e) => setTarget(e.target.value)}
          />
        )}
      </Field>
      <Field label="Meczów" className="max-w-24">
        {(control) => (
          <Input
            {...control}
            type="number"
            min={1}
            max={20}
            required
            value={matches}
            onChange={(e) => setMatches(e.target.value)}
          />
        )}
      </Field>
      <Button type="submit" variant="secondary" isLoading={setGoal.isPending}>
        Ustaw cel
      </Button>
      {setGoal.isError && <p className="w-full text-sm text-danger-400">Nie udało się zapisać celu.</p>}
    </form>
  )
}
