import { useState } from 'react'
import { Card } from '../../../components/ui/Card'
import { IconButton } from '../../../components/ui/IconButton'
import { Select } from '../../../components/ui/Input'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useRoster } from '../../roster/hooks/useRoster'
import { useDeleteGoal, useGoals } from '../hooks/useGoals'
import { formatGoalValue, goalMetricLabels } from '../labels'
import { GoalForm } from './GoalForm'

/** "Nad czym pracuję": goals with progress over the latest matches; the staff can pick any player. */
export function GoalsCard() {
  const canManage = useIsCoachOrManager()
  const [userId, setUserId] = useState<string | null>(null)
  const { data: roster } = useRoster()
  const { data: goals, isPending, isError } = useGoals(userId)
  const deleteGoal = useDeleteGoal()

  return (
    <Card className="flex w-full flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="font-semibold">Cele</h2>
        {canManage && (
          <Select
            aria-label="Czyje cele"
            className="!w-auto"
            value={userId ?? ''}
            onChange={(event) => setUserId(event.target.value || null)}
          >
            <option value="">Moje</option>
            {roster
              ?.filter((member) => member.role !== 'Guest')
              .map((member) => (
                <option key={member.id} value={member.id}>
                  {member.inGameNickname ?? member.displayName}
                </option>
              ))}
          </Select>
        )}
      </div>

      {isPending && <SectionLoading label="Ładowanie celów…" compact />}
      {isError && <SectionError message="Nie udało się pobrać celów." compact />}
      {goals?.length === 0 && (
        <p className="text-sm text-text-muted">Brak celu — ustaw, nad czym pracować.</p>
      )}

      {goals && goals.length > 0 && (
        <ul className="flex flex-col gap-3">
          {goals.map((goal) => {
            const label = `${goalMetricLabels[goal.metric]} co najmniej ${formatGoalValue(goal.metric, goal.target)}`
            return (
              <li key={goal.id} className="flex items-start gap-2">
                <div className="min-w-0 flex-1">
                  <p className="text-sm font-medium">{label}</p>
                  <progress
                    className="h-2 w-full accent-primary-500"
                    max={goal.matches}
                    value={goal.metCount}
                    aria-label={label}
                  />
                  <p className="text-xs text-text-muted">
                    {goal.metCount} z {goal.matches} meczów spełnia cel
                    {goal.values.length > 0 &&
                      ` · ostatnie: ${goal.values.map((v) => formatGoalValue(goal.metric, v)).join(', ')}`}
                  </p>
                </div>
                <IconButton icon="close" label="Usuń cel" onClick={() => deleteGoal.mutate(goal.id)} />
              </li>
            )
          })}
        </ul>
      )}
      {deleteGoal.isError && <p className="text-sm text-danger-400">Nie udało się usunąć celu.</p>}

      <GoalForm userId={userId} />
    </Card>
  )
}
