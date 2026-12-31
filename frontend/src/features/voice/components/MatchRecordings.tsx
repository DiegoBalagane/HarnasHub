import { Link } from 'react-router-dom'
import { AsyncContent } from '../../../components/ui/AsyncContent'
import { EmptyState } from '../../../components/ui/EmptyState'
import { useVoiceRecordings } from '../hooks/useVoice'
import { RecordingList } from './RecordingList'
import { VoiceControls } from './VoiceControls'

/** The "Nagrania" tab of a match. */
export function MatchRecordings({ matchResultId }: { matchResultId: string }) {
  const query = useVoiceRecordings(matchResultId)

  return (
    <>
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
            <EmptyState
              title="Do tego meczu nie ma nagrania."
              description="Nagranie pojawia się samo, gdy rywal i dzień zgadzają się z kalendarzem. Inne przypniesz z listy wszystkich nagrań."
            />
          )
        }
      </AsyncContent>
      <Link
        to="/recordings"
        className="inline-flex min-h-11 items-center self-start text-sm text-primary-400"
      >
        Wszystkie nagrania
      </Link>
    </>
  )
}
