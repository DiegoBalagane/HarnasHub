import { Link } from 'react-router-dom'
import { Card } from '../../../components/ui/Card'
import { SectionError } from '../../../components/ui/SectionStates'
import { toIsoDate } from '../../availability/weekDates'
import { TaskRow } from '../../tasks/components/TaskRow'
import { useMyTasks } from '../../tasks/hooks/useTasks'
import { groupTasks, isOpenTask } from '../../tasks/taskSections'

const visibleTasks = 4

/** The current user's open tasks, late ones first; hidden when there is nothing to do. */
export function MyTasksCard() {
  const { data: tasks, isError } = useMyTasks()

  if (isError) return <SectionError compact message="Nie udało się pobrać zadań." />

  const today = toIsoDate(new Date())
  const open = groupTasks((tasks ?? []).filter(isOpenTask), today).flatMap((section) => section.tasks)
  if (open.length === 0) return null

  return (
    <Card aria-labelledby="my-tasks-title">
      <div className="flex items-center justify-between gap-2">
        <h2 id="my-tasks-title" className="font-semibold">
          Twoje zadania ({open.length})
        </h2>
        <Link
          to="/tasks?view=mine"
          className="inline-flex min-h-11 items-center text-sm text-text-muted underline"
        >
          Wszystkie
        </Link>
      </div>
      <ul>
        {open.slice(0, visibleTasks).map((task) => (
          <TaskRow key={task.id} task={task} today={today} compact />
        ))}
      </ul>
    </Card>
  )
}
