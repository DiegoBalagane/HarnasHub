import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { PageHeader } from '../../components/ui/PageHeader'
import { useIsGuest } from '../../features/auth/hooks/useIsGuest'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { useCompleteSteamLink } from '../../features/roster/hooks/useSteamLink'
import { parseSteamCallback } from '../../features/roster/steamCallback'

const failureMessages = {
  cancelled: 'Anulowano logowanie na stronie Steam.',
  invalid: 'Nie udało się odczytać odpowiedzi ze Steam. Zacznij od nowa w ustawieniach.',
} as const

/** Landing point after Steam sign-in. Deliberately public, so a browser without a session can say so instead of dropping the context. */
export function SteamCallbackPage() {
  const isAuthenticated = useAuthStore((state) => state.isAuthenticated)
  const isGuest = useIsGuest()
  const navigate = useNavigate()
  const [callback] = useState(() => parseSteamCallback(window.location.hash))
  const { mutateAsync } = useCompleteSteamLink()
  const [failure, setFailure] = useState<string | null>(null)
  const handled = useRef(false)
  const canComplete = isAuthenticated && !isGuest

  useEffect(() => {
    if (handled.current) return
    handled.current = true

    // Drop Steam's response from the address bar and history before anything is sent.
    window.history.replaceState(window.history.state, '', window.location.pathname)

    if (!canComplete || callback.kind !== 'response') return

    // The promise, not mutate() callbacks: those are lost when StrictMode remounts the effect.
    mutateAsync(callback).then(
      () => navigate('/settings', { replace: true, state: { steamLinked: true } }),
      (error: Error) => setFailure(error.message),
    )
  }, [callback, canComplete, mutateAsync, navigate])

  if (!isAuthenticated) {
    return (
      <Message
        text="Ta przeglądarka nie jest zalogowana do HarnasHub. Zaloguj się tutaj i połącz Steam ponownie albo zrób to na komputerze."
        linkTo="/login"
        linkLabel="Zaloguj się"
      />
    )
  }

  if (isGuest) {
    return (
      <Message
        text="Konto oczekuje na przydzielenie roli przez managera."
        linkTo="/dashboard"
        linkLabel="Wróć"
      />
    )
  }

  const message = callback.kind === 'response' ? failure : failureMessages[callback.kind]

  if (message) {
    return <Message text={message} linkTo="/settings" linkLabel="Wróć do ustawień" />
  }

  return (
    <p role="status" className="text-center text-neutral-400">
      Łączenie konta Steam…
    </p>
  )
}

/** A readable outcome with one way forward. */
function Message({ text, linkTo, linkLabel }: { text: string; linkTo: string; linkLabel: string }) {
  return (
    <>
      <PageHeader title="Konto Steam" />
      <p role="alert" className="text-sm text-neutral-200">
        {text}
      </p>
      <Link to={linkTo} className="w-fit text-sm text-primary-400 underline hover:text-primary-300">
        {linkLabel}
      </Link>
    </>
  )
}
