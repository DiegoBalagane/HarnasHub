import { Link, useSearchParams } from 'react-router-dom'
import { EmptyState } from '../../components/ui/EmptyState'
import { PageHeader } from '../../components/ui/PageHeader'
import { SectionError, SectionLoading } from '../../components/ui/SectionStates'
import { MatchSheet } from '../../features/match-sheet/MatchSheet'
import { useUpcomingEvents } from '../../features/calendar/hooks/useCalendar'

/** "Ściąga na mecz" of the event named by `?event=`: everything to read before playing, on one phone screen. */
export function MatchSheetPage() {
  const [searchParams] = useSearchParams()
  // Past events too: the sheet stays useful once the match has started.
  const { data: events, isPending, isError } = useUpcomingEvents(true)
  const event = events?.find((candidate) => candidate.id === searchParams.get('event'))

  return (
    <>
      <PageHeader title="Ściąga na mecz" />
      {isPending && <SectionLoading label="Ładowanie ściągi…" />}
      {isError && <SectionError message="Nie udało się pobrać wydarzenia." />}
      {events && !event && (
        <EmptyState
          title="Nie ma takiego wydarzenia."
          action={
            <Link
              to="/calendar"
              className="inline-flex min-h-11 items-center text-sm text-primary-400 underline"
            >
              Przejdź do Kalendarza
            </Link>
          }
        />
      )}
      {event && <MatchSheet event={event} />}
    </>
  )
}
