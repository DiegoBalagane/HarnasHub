import { confirmAction } from '../../../components/confirmAction'
import { IconButton } from '../../../components/ui/IconButton'
import type { PlayerGoal } from '../../../services/goalsApi'
import { useDeleteGoal } from '../hooks/useGoals'
import { formatGoalValue, goalMetricLabels } from '../labels'

/** Goals with their progress bars; removing one asks for confirmation first. */
export function GoalList({ goals }: { goals: PlayerGoal[] }) {
  const deleteGoal = useDeleteGoal()

  async function remove(goalId: string, label: string) {
    const confirmed = await confirmAction({
      title: 'Usunąć cel?',
      message: `Cel „${label}” zniknie na stałe.`,
    })
    if (confirmed) deleteGoal.mutate(goalId)
  }

  return (
    <>
      <ul className="flex flex-col gap-3">
        {goals.map((goal) => {
          const label = `${goalMetricLabels[goal.metric]} co najmniej ${formatGoalValue(goal.metric, goal.target)}`
          return (
            <li key={goal.id} className="flex items-start gap-2">
              <div className="min-w-0 flex-1">
                <p className="text-sm font-medium">{label}</p>
                <progress
                  className="h-2 w-full appearance-none overflow-hidden rounded-full bg-surface-raised [&::-moz-progress-bar]:bg-primary-500 [&::-webkit-progress-bar]:bg-surface-raised [&::-webkit-progress-value]:bg-primary-500"
                  max={goal.matches}
                  value={goal.metCount}
                  aria-label={label}
                />
                <p className="text-xs text-text-muted">
                  {goal.metCount} z {goal.matches} {goal.matches === 1 ? 'meczu' : 'meczów'} spełnia cel
                  {goal.values.length > 0 &&
                    ` · ostatnie: ${goal.values.map((v) => formatGoalValue(goal.metric, v)).join(', ')}`}
                </p>
              </div>
              <IconButton icon="close" label="Usuń cel" onClick={() => void remove(goal.id, label)} />
            </li>
          )
        })}
      </ul>
      {deleteGoal.isError && <p className="text-sm text-danger-400">Nie udało się usunąć celu.</p>}
    </>
  )
}
