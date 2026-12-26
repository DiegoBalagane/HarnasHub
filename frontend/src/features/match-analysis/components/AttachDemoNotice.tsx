import { Link } from 'react-router-dom'
import { useAttachDemo } from '../hooks/useMatchAnalysis'
import { AttachDemoOutcome } from './AttachDemoOutcome'

/** What the last attached demo left to decide. Kept apart from the button, which leaves the page together with
 * the "no timeline yet" card as soon as the demo is in. */
export function AttachDemoNotice({ matchResultId }: { matchResultId: string }) {
  const attachDemo = useAttachDemo(matchResultId)
  const outcome = attachDemo.isSucceeded ? attachDemo.result : undefined

  if (!outcome || outcome.needsConfirmation) return null

  return (
    <>
      <AttachDemoOutcome analysis={outcome} />
      {outcome.duplicateOf && (
        <p role="alert" className="text-sm text-warning-300">
          Ta demka to ten sam mecz co zapisany z rywalem {outcome.duplicateOf.opponent} (
          {new Date(outcome.duplicateOf.playedAtUtc).toLocaleDateString('pl-PL')}), więc statystyki liczą się
          teraz podwójnie.{' '}
          <Link className="underline" to={`/results/${outcome.duplicateOf.matchResultId}`}>
            Otwórz tamten mecz
          </Link>
        </p>
      )}
      {!outcome.ourTeamResolved && (
        <p className="text-sm text-warning-300">
          Oś czasu zapisana, ale nie rozpoznano naszej drużyny. Przypisz graczy z demki w zakładce „Przegląd”
          i podmień demkę.
        </p>
      )}
    </>
  )
}
