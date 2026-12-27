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

/** Players see their own tasks; Coach/Manager start on the whole team (`?view=mine` for own) and assign new ones. */
export function TasksPage() {
  const canManage = useIsCoachOrManager()
  const [searchParams, setSearchParams] = useSearchParams()
  const view = canManage && searchParams.get('view') !== 'mine' ? 'team' : 'mine'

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
