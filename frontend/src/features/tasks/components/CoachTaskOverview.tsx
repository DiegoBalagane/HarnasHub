import { useState } from 'react'
import { ClampedText } from '../../../components/ClampedText'
import { Badge, type BadgeTone } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Menu } from '../../../components/ui/Menu'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useHiddenIds } from '../../../services/deferredDelete'
import type { TaskStatus, TeamTaskWithAssignee } from '../../../services/tasksApi'
import { toIsoDate } from '../../availability/weekDates'
import { useAllTasks, useApproveTask, useDeleteTaskWithUndo, useRejectTask } from '../hooks/useTasks'
import { taskStatusLabels } from '../labels'
import { dueLabel, sectionOfTask } from '../taskSections'
import { TaskEditRow } from './TaskEditRow'

const statusTones: Record<TaskStatus, BadgeTone> = {
  Todo: 'neutral',
  PendingReview: 'warning',
  Done: 'success',
  NeedsRework: 'danger',
}

function groupByPlayer(tasks: TeamTaskWithAssignee[]) {
  const groups = new Map<string, { id: string; name: string; tasks: TeamTaskWithAssignee[] }>()

  for (const task of tasks) {
    const group = groups.get(task.assignedToUserId) ?? {
      id: task.assignedToUserId,
      name: task.assignedToDisplayName,
      tasks: [],
    }
    group.tasks.push(task)
    groups.set(task.assignedToUserId, group)
  }

  return [...groups.values()]
}

/** Coach/Manager view of every player's tasks: one main action per row, the rest under "…". */
export function CoachTaskOverview() {
  const { data: tasks, isPending, isError } = useAllTasks()
  const approveTask = useApproveTask()
  const rejectTask = useRejectTask()
  const deleteTask = useDeleteTaskWithUndo()
  const hidden = useHiddenIds((state) => state.ids)
  const [editingTaskId, setEditingTaskId] = useState<string | null>(null)

  if (isPending) return <SectionLoading label="Ładowanie zadań zespołu…" />
  if (isError) return <SectionError message="Nie udało się pobrać zadań zespołu." />

  const visible = tasks.filter((task) => !hidden.has(task.id))
  if (visible.length === 0) {
    return (
      <EmptyState
        icon="tasks"
        title="Brak przydzielonych zadań."
        description="Przydziel pierwsze zadanie przyciskiem u góry."
      />
    )
  }

  const today = toIsoDate(new Date())

  return (
    <div className="flex w-full flex-col gap-4">
      {groupByPlayer(visible).map((group) => (
        <Card key={group.id}>
          <h2 className="mb-2 font-semibold">{group.name}</h2>
          <ul className="flex flex-col divide-y divide-surface-border">
            {group.tasks.map((task) =>
              editingTaskId === task.id ? (
                <TaskEditRow key={task.id} task={task} onDone={() => setEditingTaskId(null)} />
              ) : (
                <li key={task.id} className="flex flex-wrap items-center gap-2 py-2">
                  {/* A done task has no main button, so its menu fits beside the text. */}
                  <div
                    className={`min-w-0 flex-1 ${task.status === 'Done' ? 'basis-40' : 'basis-full sm:basis-40'}`}
                  >
                    <ClampedText text={task.title} className="font-medium" />
                    {task.description && (
                      <ClampedText text={task.description} className="text-sm text-text-muted" />
                    )}
                    <p className="mt-1 flex flex-wrap items-center gap-2 text-xs text-text-muted">
                      <Badge tone={statusTones[task.status]}>{taskStatusLabels[task.status]}</Badge>
                      {task.dueAtUtc && (
                        <span className={sectionOfTask(task, today) === 'overdue' ? 'text-danger-400' : ''}>
                          Termin: {dueLabel(task.dueAtUtc, today)}
                        </span>
                      )}
                    </p>
                  </div>

                  {task.status !== 'Done' && (
                    <Button
                      size="sm"
                      variant="secondary"
                      isLoading={approveTask.isPending && approveTask.variables === task.id}
                      onClick={() => approveTask.mutate(task.id)}
                    >
                      Zalicz
                    </Button>
                  )}
                  <Menu
                    label={`Więcej: ${task.title}`}
                    items={[
                      ...(task.status === 'PendingReview'
                        ? [
                            {
                              label: 'Do poprawy',
                              icon: 'alert' as const,
                              onSelect: () => rejectTask.mutate(task.id),
                            },
                          ]
                        : []),
                      { label: 'Edytuj', icon: 'edit', onSelect: () => setEditingTaskId(task.id) },
                      {
                        label: 'Usuń',
                        icon: 'trash',
                        danger: true,
                        onSelect: () => deleteTask(task.id, `Usunięto „${task.title}”.`),
                      },
                    ]}
                  />
                </li>
              ),
            )}
          </ul>
        </Card>
      ))}
    </div>
  )
}
