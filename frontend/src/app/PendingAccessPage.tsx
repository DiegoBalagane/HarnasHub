import { useState } from 'react'
import { Button } from '../components/ui/Button'
import { renewSession, type RenewalOutcome } from '../services/sessionRenewal'

/** Screen shown to a signed-in Guest whose access level hasn't been granted by a Manager yet. */
export function PendingAccessPage() {
  const [isChecking, setIsChecking] = useState(false)
  const [outcome, setOutcome] = useState<RenewalOutcome | null>(null)

  // A granted role updates the session, which replaces this screen; staying on it means nothing changed yet.
  async function checkAgain() {
    setIsChecking(true)
    setOutcome(await renewSession())
    setIsChecking(false)
  }

  return (
    <div className="flex flex-col items-center gap-6">
      <h1 className="text-center text-2xl font-bold">Poczekaj na przydzielenie roli</h1>
      <p className="max-w-sm text-center text-sm text-text-muted">
        Twoje konto zostało utworzone, ale manager drużyny musi jeszcze nadać Ci rolę — dopiero wtedy
        zobaczysz dane drużyny. Napisz do managera na Discordzie, że czekasz.
      </p>
      <Button isLoading={isChecking} onClick={() => void checkAgain()}>
        Sprawdź ponownie
      </Button>
      {!isChecking && outcome !== null && (
        <p role="status" className="max-w-sm text-center text-sm text-text-muted">
          {outcome === 'unavailable'
            ? 'Nie udało się sprawdzić. Spróbuj za chwilę.'
            : 'Rola nie została jeszcze nadana.'}
        </p>
      )}
    </div>
  )
}
