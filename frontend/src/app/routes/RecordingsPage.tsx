import { Link } from 'react-router-dom'
import { AsyncContent } from '../../components/ui/AsyncContent'
import { EmptyState } from '../../components/ui/EmptyState'
import { PageHeader } from '../../components/ui/PageHeader'
import { RecordingList } from '../../features/voice/components/RecordingList'
import { VoiceControls } from '../../features/voice/components/VoiceControls'
import { useVoiceRecordings } from '../../features/voice/hooks/useVoice'

/** Every voice recording, also those that belong to no match, with start and stop. */
export function RecordingsPage() {
  const query = useVoiceRecordings()

  return (
    <div className="flex min-w-0 flex-col gap-4">
      <Link
        to="/results"
        className="inline-flex min-h-11 w-fit items-center text-sm text-text-muted hover:text-text"
      >
        ← Mecze
      </Link>
      <PageHeader title="Nagrania rozmów" description="Słyszy je tylko drużyna." />
      <VoiceControls />
      <AsyncContent
        isLoading={query.isPending}
        isError={query.isLoadingError}
        errorMessage="Nie udało się pobrać nagrań."
        onRetry={() => void query.refetch()}
      >
        {() =>
          query.data!.length > 0 ? (
            <RecordingList recordings={query.data!} />
          ) : (
            <EmptyState title="Nie ma jeszcze żadnych nagrań." />
          )
        }
      </AsyncContent>
    </div>
  )
}
