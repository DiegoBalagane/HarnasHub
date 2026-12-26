import { PageHeader } from '../../components/ui/PageHeader'
import { AddFormModal } from '../../components/AddFormModal'
import { AddResultForm } from '../../features/results/components/AddResultForm'
import { ResultList } from '../../features/results/components/ResultList'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { useJobStore } from '../../features/jobs/stores/useJobStore'
import { ANALYZE_DEMO_SLOT } from '../../features/results/hooks/useResults'

export function ResultsPage() {
  const canManage = useIsCoachOrManager()
  // A demo analysis started here (also before a refresh) is picked up again by the form.
  const hasDemoJob = useJobStore((state) => ANALYZE_DEMO_SLOT in state.jobsBySlot)

  return (
    <>
      <PageHeader
        title="Mecze"
        actions={
          canManage && (
            <AddFormModal
              buttonLabel={hasDemoJob ? 'Wróć do dodawania meczu' : '+ Dodaj mecz'}
              title="Dodaj mecz"
            >
              {(close) => <AddResultForm onDone={close} />}
            </AddFormModal>
          )
        }
      />
      <ResultList />
    </>
  )
}
