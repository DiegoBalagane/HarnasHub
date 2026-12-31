import type { TeamTask } from '../../services/tasksApi'
import { addDaysIso, parseIsoDate } from '../availability/weekDates'

export type TaskSectionId = 'overdue' | 'todo' | 'review' | 'done'

export const taskSectionTitles: Record<TaskSectionId, string> = {
  overdue: 'Po terminie',
  todo: 'Do zrobienia',
  review: 'Czeka na zatwierdzenie',
  done: 'Zrobione',
}

/** True while the player still has to act on the task. */
export function isOpenTask(task: TeamTask): boolean {
  return task.status === 'Todo' || task.status === 'NeedsRework'
}

/** Section of one task on the given day (yyyy-MM-dd); a task is late from the day after its due date. */
export function sectionOfTask(task: TeamTask, today: string): TaskSectionId {
  if (task.status === 'Done') return 'done'
  if (task.status === 'PendingReview') return 'review'
  return task.dueAtUtc !== null && task.dueAtUtc.slice(0, 10) < today ? 'overdue' : 'todo'
}

/** Non-empty sections in display order, each sorted by due date (undated last). */
export function groupTasks<T extends TeamTask>(tasks: T[], today: string) {
  const byDue = [...tasks].sort((a, b) => (a.dueAtUtc ?? '9999').localeCompare(b.dueAtUtc ?? '9999'))
  return (['overdue', 'todo', 'review', 'done'] as const)
    .map((id) => ({ id, tasks: byDue.filter((task) => sectionOfTask(task, today) === id) }))
    .filter((section) => section.tasks.length > 0)
}

const shortDate = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short' })

/** "dziś", "jutro" or a short date for a task's due date. */
export function dueLabel(dueAtUtc: string, today: string): string {
  const due = dueAtUtc.slice(0, 10)
  if (due === today) return 'dziś'
  if (due === addDaysIso(today, 1)) return 'jutro'
  return shortDate.format(parseIsoDate(due))
}
