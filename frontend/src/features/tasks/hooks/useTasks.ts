import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useDeferredDelete } from '../../../services/deferredDelete'
import { useOptimisticMutation } from '../../../services/optimistic'
import {
  tasksApi,
  type AssignTaskPayload,
  type TeamTask,
  type UpdateTaskPayload,
} from '../../../services/tasksApi'

/** Fetches the current user's tasks, open ones first. */
export function useMyTasks() {
  return useQuery({
    queryKey: ['tasks', 'mine'],
    queryFn: tasksApi.getMyTasks,
  })
}

/** Coach/Manager: fetches every player's tasks, for the review/delete overview. */
export function useAllTasks() {
  return useQuery({
    queryKey: ['tasks', 'all'],
    queryFn: tasksApi.getAllTasks,
  })
}

/** Assigns a new task and refreshes task lists and the dashboard. */
export function useAssignTask() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: AssignTaskPayload) => tasksApi.assignTask(payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Coach/Manager: edits a task's content (title/description/due date/material) and refreshes task lists. */
export function useUpdateTask() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ taskId, payload }: { taskId: string; payload: UpdateTaskPayload }) =>
      tasksApi.updateTask(taskId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] })
    },
  })
}

/** Player: submits a task for the coach's review; the row moves at once and returns if saving fails. */
export function useSubmitTask() {
  return useOptimisticMutation<string>({
    name: 'task-submit',
    mutationFn: (taskId) => tasksApi.submitTask(taskId),
    itemId: (taskId) => taskId,
    patches: (taskId) => [
      {
        queryKey: ['tasks', 'mine'],
        apply: (tasks: TeamTask[]) =>
          tasks.map((task) => (task.id === taskId ? { ...task, status: 'PendingReview' } : task)),
        restore: (current: TeamTask[], base: TeamTask[]) =>
          current.map((task) =>
            task.id === taskId ? (base.find((old) => old.id === taskId) ?? task) : task,
          ),
      },
    ],
    invalidate: [['tasks'], ['dashboard']],
    errorMessage: 'Nie udało się oznaczyć zadania. Przywrócono poprzedni stan.',
  })
}

/** Coach/Manager: confirms a task as done and refreshes task lists and the dashboard. */
export function useApproveTask() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (taskId: string) => tasksApi.approveTask(taskId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Coach/Manager: sends a task back for rework and refreshes task lists and the dashboard. */
export function useRejectTask() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (taskId: string) => tasksApi.rejectTask(taskId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Coach/Manager: removes a task with a few seconds to undo, e.g. one assigned by mistake. */
export function useDeleteTaskWithUndo() {
  return useDeferredDelete({
    remove: (taskId) => tasksApi.deleteTask(taskId),
    invalidate: [['tasks'], ['dashboard']],
    errorMessage: 'Nie udało się usunąć zadania.',
  })
}
