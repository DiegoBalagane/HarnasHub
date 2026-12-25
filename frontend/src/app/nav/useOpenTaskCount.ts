import { useMyTasks } from '../../features/tasks/hooks/useTasks'

/** Number of the current player's tasks still to be done (overdue ones included). */
export function useOpenTaskCount(): number {
  const { data } = useMyTasks()
  return Array.isArray(data)
    ? data.filter((task) => task.status === 'Todo' || task.status === 'NeedsRework').length
    : 0
}
