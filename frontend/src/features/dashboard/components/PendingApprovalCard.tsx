import { Link } from 'react-router-dom'
import { Card } from '../../../components/ui/Card'
import { useAllTasks } from '../../tasks/hooks/useTasks'

/** Coach/Manager: how many tasks wait for approval; hidden when none do. */
export function PendingApprovalCard() {
  const { data: tasks } = useAllTasks()
  const pending = tasks?.filter((task) => task.status === 'PendingReview').length ?? 0

  if (pending === 0) return null

  return (
    <Card>
      <Link to="/tasks?view=team" className="flex min-h-11 items-center justify-between gap-2 font-semibold">
        <span>Do zatwierdzenia ({pending})</span>
        <span aria-hidden="true">→</span>
      </Link>
    </Card>
  )
}
