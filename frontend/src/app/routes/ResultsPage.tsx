import { Link } from 'react-router-dom'
import { PageHeader } from '../../components/ui/PageHeader'
import { AddFormModal } from '../../components/AddFormModal'
import { AddResultForm } from '../../features/results/components/AddResultForm'
import { ResultList } from '../../features/results/components/ResultList'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { useJobStore } from '../../features/jobs/stores/useJobStore'
import { ANALYZE_DEMO_SLOT } from '../../features/results/hooks/useResults'
import { useVoiceStatus } from '../../features/voice/hooks/useVoice'

export function ResultsPage() {
  const canManage = useIsCoachOrManager()
  // A demo analysis started here (also before a refresh) is picked up again by the form.
  const hasDemoJob = useJobStore((state) => ANALYZE_DEMO_SLOT in state.jobsBySlot)
  const { data: voice } = useVoiceStatus()
  const hasVoice = voice?.isConfigured === true || voice?.hasRecordings === true

  return (
    <>
      <PageHeader
        title="Mecze"
        actions={
          <>
            {hasVoice && (
              <Link
                to="/recordings"
                className="inline-flex min-h-11 items-center px-2 text-sm text-primary-400"
              >
                {voice?.recording ? '● Trwa nagrywanie' : 'Nagrania rozmów'}
              </Link>
            )}
            {canManage && (
              <AddFormModal
                buttonLabel={hasDemoJob ? 'Wróć do dodawania meczu' : '+ Dodaj mecz'}
                title="Dodaj mecz"
              >
                {(close) => <AddResultForm onDone={close} />}
              </AddFormModal>
            )}
          </>
        }
      />
      <ResultList />
    </>
  )
}
