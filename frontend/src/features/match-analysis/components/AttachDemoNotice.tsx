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
      {!outcome.ourTeamResolved && (
        <p className="text-sm text-warning-300">
          Oś czasu zapisana, ale nie rozpoznano naszej drużyny. Przypisz graczy z demki w zakładce „Przegląd”
          i podmień demkę.
        </p>
      )}
    </>
  )
}
