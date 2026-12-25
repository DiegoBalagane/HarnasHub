import { useCallback, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { steamProfileUrl } from '../../../constants'
import type { TeamMember } from '../../../services/rosterApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster } from '../hooks/useRoster'
import { useSteamConnect, useUnlinkSteam } from '../hooks/useSteamLink'

/** "Konto Steam" settings card: connect, confirm, change or disconnect — the player never types or sees an account number. */
export function SteamConnectionSettings() {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const location = useLocation()
  const { connect, isRedirecting, error: connectError } = useSteamConnect()
  const unlink = useUnlinkSteam()
  const [isConfirmingUnlink, setConfirmingUnlink] = useState(false)
  const [wasTheirs, setWasTheirs] = useState(false)
  const cancelUnlink = useCallback(() => setConfirmingUnlink(false), [])
  const me = roster?.find((member) => member.id === userId)

  if (!me) {
    return null
  }

  const justLinked = (location.state as { steamLinked?: boolean } | null)?.steamLinked === true
  const errorMessage = connectError?.message ?? unlink.error?.message
  const connectLabel = me.steamId64
    ? me.steamLinkedAtUtc
      ? 'Zmień konto'
      : 'Potwierdź przez Steam'
    : 'Połącz ze Steam'

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="font-semibold">Konto Steam</h2>
      <ConnectionStatus member={me} />

      {justLinked && me.steamLinkedAtUtc && (
        <p role="status" className="text-sm text-success-400">
          Połączono konto Steam.
        </p>
      )}

      <div className="flex flex-wrap items-center gap-2">
        <Button
          size="sm"
          variant={me.steamLinkedAtUtc ? 'secondary' : 'primary'}
          disabled={isRedirecting}
          onClick={connect}
        >
          {isRedirecting ? 'Przekierowuję do Steam…' : connectLabel}
        </Button>
        {me.steamId64 && (
          <Button
            size="sm"
            variant="ghost"
            disabled={unlink.isPending}
            onClick={() => {
              setWasTheirs(false)
              setConfirmingUnlink(true)
            }}
          >
            Odłącz
          </Button>
        )}
      </div>
      <p className="text-xs text-text-subtle">
        Zalogujesz się na stronie Steam. HarnasHub nie widzi Twojego hasła.
      </p>

      {errorMessage && (
        <p role="alert" className="text-sm text-danger-400">
          {errorMessage}
        </p>
      )}

      {isConfirmingUnlink && (
        <ConfirmDialog
          title="Odłączyć konto Steam?"
          message={
            <>
              <p>Zapisane statystyki zostaną. Nowe demki nie dopasują Cię automatycznie.</p>
              {!me.steamLinkedAtUtc && (
                <label className="mt-2 flex items-start gap-2">
                  <input
                    type="checkbox"
                    checked={wasTheirs}
                    onChange={(event) => setWasTheirs(event.target.checked)}
                  />
                  <span>
                    To było moje konto Steam. Przy usunięciu konta w HarnasHub usuń też jego statystyki.
                  </span>
                </label>
              )}
            </>
          }
          confirmLabel="Odłącz"
          onConfirm={() => {
            setConfirmingUnlink(false)
            unlink.mutate(!me.steamLinkedAtUtc && wasTheirs)
          }}
          onCancel={cancelUnlink}
        />
      )}
    </Card>
  )
}

/** One line saying whether an account is connected and whether Steam itself confirmed it. */
function ConnectionStatus({ member }: { member: TeamMember }) {
  if (!member.steamId64) {
    return (
      <p className="text-sm text-text-muted">
        Połącz konto, aby automatycznie dopasować Cię do statystyk z demek.
      </p>
    )
  }

  return (
    <div className="flex flex-col gap-1 text-sm">
      {member.steamLinkedAtUtc ? (
        <p className="text-success-400">
          Połączono · {new Date(member.steamLinkedAtUtc).toLocaleDateString('pl-PL')}
        </p>
      ) : (
        <p className="text-text-muted">Połączono ręcznie, niepotwierdzone przez Steam</p>
      )}
      <a
        href={steamProfileUrl(member.steamId64)}
        target="_blank"
        rel="noopener noreferrer"
        className="inline-flex min-h-11 w-fit items-center text-text-muted underline hover:text-text"
      >
        Zobacz profil Steam
      </a>
    </div>
  )
}
