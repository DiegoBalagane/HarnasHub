import { useSearchParams } from 'react-router-dom'
import { PageHeader } from '../../components/ui/PageHeader'
import { SegmentedControl } from '../../components/ui/SegmentedControl'
import { AddFormModal } from '../../components/AddFormModal'
import { AssignTaskForm } from '../../features/tasks/components/AssignTaskForm'
import { CoachTaskOverview } from '../../features/tasks/components/CoachTaskOverview'
import { TaskList } from '../../features/tasks/components/TaskList'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'

const views = [
  { id: 'mine', label: 'Moje' },
  { id: 'team', label: 'Drużyna' },
] as const

/** The user's own tasks; Coach/Manager can switch to the whole team (`?view=team`) and assign new ones. */
export function TasksPage() {
  const canManage = useIsCoachOrManager()
  const [searchParams, setSearchParams] = useSearchParams()
  const view = canManage && searchParams.get('view') === 'team' ? 'team' : 'mine'

  return (
    <>
      <PageHeader
        title="Zadania"
        actions={
          canManage && (
            <AddFormModal buttonLabel="+ Przydziel zadanie" title="Przydziel zadanie">
              {(close) => <AssignTaskForm onDone={close} />}
            </AddFormModal>
          )
        }
      />
      {canManage && (
        <SegmentedControl
          label="Czyje zadania"
          className="self-start"
          options={views}
          value={view}
          onChange={(next) => setSearchParams({ view: next })}
        />
      )}
      {view === 'team' ? <CoachTaskOverview /> : <TaskList />}
    </>
  )
}
