import { taskStatusColors, taskStatusLabels } from '../labels'
import { useMyTasks, useSubmitTask } from '../hooks/useTasks'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { Icon } from '../../../components/ui/Icon'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

/** Lists the current user's own tasks, with a button to submit open/rework ones for the coach's review. */
export function TaskList() {
  const { data: tasks, isLoading, isError } = useMyTasks()
  const submitTask = useSubmitTask()

  if (isLoading) {
    return <SectionLoading label="Ładowanie zadań…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać zadań." />
  }

  if (tasks?.length === 0) {
    return <p className="text-text-muted">Brak przypisanych zadań.</p>
  }

  return (
    <ul className="flex w-full flex-col gap-3">
      {tasks?.map((task) => (
        <li
          key={task.id}
          className="flex flex-wrap items-start justify-between gap-3 rounded-md border border-surface-border p-4"
        >
          <div className="min-w-0 flex-1 basis-48">
            <p
              className={task.status === 'Done' ? 'font-medium line-through text-text-subtle' : 'font-medium'}
            >
              {task.title}
            </p>
            <p className={`text-xs ${taskStatusColors[task.status]}`}>{taskStatusLabels[task.status]}</p>
            {task.description && <p className="text-sm text-text-muted">{task.description}</p>}
            {task.trainingMaterialUrl && (
              <a
                href={task.trainingMaterialUrl}
                target="_blank"
                rel="noreferrer"
                className="mt-1 inline-block text-sm text-primary-400 hover:text-primary-300"
              >
                <Icon name="link" className="inline h-4 w-4 align-text-bottom" /> {task.trainingMaterialTitle}
              </a>
            )}
            {task.dueAtUtc && (
              <p className="text-xs text-text-subtle">
                Termin: {dateFormatter.format(new Date(task.dueAtUtc))}
              </p>
            )}
          </div>

          {(task.status === 'Todo' || task.status === 'NeedsRework') && (
            <button
              onClick={() => submitTask.mutate(task.id)}
              disabled={submitTask.isPending}
              className="rounded-md border border-surface-border px-3 py-1 text-xs hover:border-control-border disabled:opacity-50"
            >
              Zrealizowane
            </button>
          )}
        </li>
      ))}
    </ul>
  )
}
