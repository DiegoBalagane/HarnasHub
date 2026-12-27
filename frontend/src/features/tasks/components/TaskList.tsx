import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { toIsoDate } from '../../availability/weekDates'
import { useMyTasks } from '../hooks/useTasks'
import { groupTasks, taskSectionTitles } from '../taskSections'
import { TaskRow } from './TaskRow'

/** The current user's tasks: late ones first, finished ones folded away. */
export function TaskList() {
  const { data: tasks, isPending, isError } = useMyTasks()
  const isStaff = useIsCoachOrManager()

  if (isPending) return <SectionLoading label="Ładowanie zadań…" />
  if (isError) return <SectionError message="Nie udało się pobrać zadań." />
  if (tasks.length === 0) {
    const description = isStaff ? 'Zadania zawodników są w widoku „Drużyna”.' : 'Trener doda je tutaj.'
    return <EmptyState icon="tasks" title="Nie masz zadań." description={description} />
  }

  const today = toIsoDate(new Date())

  return (
    <div className="flex w-full flex-col gap-4">
      {groupTasks(tasks, today).map((section) => {
        const rows = (
          <ul className="flex flex-col gap-2">
            {section.tasks.map((task) => (
              <TaskRow key={task.id} task={task} today={today} />
            ))}
          </ul>
        )
        const title = `${taskSectionTitles[section.id]} (${section.tasks.length})`

        return (
          <Card key={section.id}>
            {section.id === 'done' ? (
              <details>
                <summary className="flex min-h-11 cursor-pointer items-center font-semibold">{title}</summary>
                {rows}
              </details>
            ) : (
              <>
                <h2 className="mb-2 font-semibold">{title}</h2>
                {rows}
              </>
            )}
          </Card>
        )
      })}
    </div>
  )
}
