import { memo } from 'react'
import { ClampedText } from '../../../components/ClampedText'
import { Badge } from '../../../components/ui/Badge'
import { Icon } from '../../../components/ui/Icon'
import type { TeamTask } from '../../../services/tasksApi'
import { useSubmitTask } from '../hooks/useTasks'
import { dueLabel, isOpenTask, sectionOfTask } from '../taskSections'

interface TaskRowProps {
  task: TeamTask
  /** Today as yyyy-MM-dd. */
  today: string
  /** Hides the description and material link (the dashboard list). */
  compact?: boolean
}

/** One of the current user's tasks; the box sends it to the coach with a single tap. */
export const TaskRow = memo(function TaskRow({ task, today, compact = false }: TaskRowProps) {
  const submit = useSubmitTask()
  const open = isOpenTask(task)
  const late = sectionOfTask(task, today) === 'overdue'

  return (
    <li className="flex items-start gap-2">
      {open ? (
        <label className="flex h-11 w-11 shrink-0 cursor-pointer items-center justify-center">
          <input
            type="checkbox"
            checked={false}
            disabled={submit.isPending && submit.variables === task.id}
            onChange={() => submit.mutate(task.id)}
            aria-label={`Zrobione: ${task.title}`}
            className="h-5 w-5 accent-primary-500"
          />
        </label>
      ) : (
        <span className="flex h-11 w-11 shrink-0 items-center justify-center text-success-400">
          <Icon name={task.status === 'Done' ? 'check' : 'clock'} />
        </span>
      )}

      {/* The deadline goes under the text on narrow screens and in the dashboard card, so titles get the full width. */}
      <div className={`flex min-w-0 flex-1 flex-col ${compact ? '' : 'sm:flex-row sm:items-start sm:gap-2'}`}>
        <div className="flex min-h-11 min-w-0 flex-1 flex-col justify-center">
          {compact ? (
            <p className="line-clamp-2 text-text">{task.title}</p>
          ) : (
            <ClampedText
              text={task.title}
              className={task.status === 'Done' ? 'text-text-muted line-through' : 'text-text'}
            />
          )}
          {!compact && task.description && (
            <ClampedText text={task.description} className="text-sm text-text-muted" />
          )}
          {!compact && task.trainingMaterialUrl && (
            <a
              href={task.trainingMaterialUrl}
              target="_blank"
              rel="noreferrer"
              className="inline-flex min-h-11 items-center gap-1 text-sm text-primary-400"
            >
              <Icon name="link" className="h-4 w-4 shrink-0" /> {task.trainingMaterialTitle}
            </a>
          )}
        </div>

        {(task.status === 'NeedsRework' || (open && task.dueAtUtc)) && (
          <div
            className={`flex shrink-0 gap-2 ${compact ? '' : 'sm:flex-col sm:items-end sm:gap-1 sm:pt-3'}`}
          >
            {task.status === 'NeedsRework' && (
              <Badge tone="danger" icon="alert">
                Do poprawy
              </Badge>
            )}
            {open && task.dueAtUtc && (
              <span className={`text-xs ${late ? 'text-danger-400' : 'text-text-muted'}`}>
                {late ? 'po terminie, ' : ''}
                {dueLabel(task.dueAtUtc, today)}
              </span>
            )}
          </div>
        )}
      </div>
    </li>
  )
})
