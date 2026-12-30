import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useGoals } from '../hooks/useGoals'
import { GoalForm } from './GoalForm'
import { GoalList } from './GoalList'

/** One player's goals with the form that adds them; null is the signed-in member. */
export function PlayerGoals({ userId }: { userId: string | null }) {
  const { data: goals, isPending, isError } = useGoals(userId)

  return (
    <>
      {isPending && <SectionLoading label="Ładowanie celów…" compact />}
      {isError && <SectionError message="Nie udało się pobrać celów." compact />}
      {goals?.length === 0 && (
        <p className="text-sm text-text-muted">Brak celu — ustaw, nad czym pracować.</p>
      )}
      {goals && goals.length > 0 && <GoalList goals={goals} />}
      <GoalForm userId={userId} />
    </>
  )
}
