import { PageHeader } from '../../components/ui/PageHeader'
import { AddFormModal } from '../../components/AddFormModal'
import { AddResultForm } from '../../features/results/components/AddResultForm'
import { ResultList } from '../../features/results/components/ResultList'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'

export function ResultsPage() {
  const canManage = useIsCoachOrManager()

  return (
    <>
      <PageHeader
        title="Mecze"
        actions={
          canManage && (
            <AddFormModal buttonLabel="+ Dodaj mecz" title="Dodaj mecz">
              {(close) => <AddResultForm onDone={close} />}
            </AddFormModal>
          )
        }
      />
      <ResultList />
    </>
  )
}
