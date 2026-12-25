import { useQuery } from '@tanstack/react-query'
import { Button } from '../../../components/ui/Button'
import { calendarApi } from '../../../services/calendarApi'
import { isFaceitRoomUrl } from '../faceitRoom'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useLinkOpponentFaceit, useOpponentReport } from '../../opponentReport/hooks/useOpponentReport'

/** "Dodaj rywala z tego meczu": shown when the event links a FACEIT room and the opponent is not connected yet. */
export function FaceitRoomLink({ eventId, opponent }: { eventId: string; opponent: string }) {
  const events = useQuery({
    queryKey: ['calendar', 'events', 'with-past'],
    queryFn: () => calendarApi.getUpcomingEvents(true),
  })
  const url = events.data?.find((event) => event.id === eventId)?.url
  const roomUrl = isFaceitRoomUrl(url) ? url : null
  const report = useOpponentReport(roomUrl ? opponent : '')
  const link = useLinkOpponentFaceit(opponent)

  if (!roomUrl || !report.data?.faceitConfigured || report.data.link) return null

  return (
    <div className="flex flex-col items-start gap-2">
      <Button variant="secondary" disabled={link.isBusy} onClick={() => link.start(roomUrl)}>
        Dodaj rywala z tego meczu
      </Button>
      <JobProgress job={link.job} isStarting={link.isStarting} error={link.error} />
    </div>
  )
}
