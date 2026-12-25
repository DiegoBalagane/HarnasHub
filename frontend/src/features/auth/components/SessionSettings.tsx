import { useMutation } from '@tanstack/react-query'
import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { sessionsApi } from '../../../services/sessionsApi'
import { useAuthStore } from '../stores/useAuthStore'

/** "Sesje" settings card: signs the account out on every device, for a lost phone or a shared computer. */
export function SessionSettings() {
  const clearSession = useAuthStore((state) => state.clearSession)
  const navigate = useNavigate()
  const [isConfirming, setConfirming] = useState(false)
  const cancel = useCallback(() => setConfirming(false), [])
  const logout = useMutation({
    mutationFn: sessionsApi.logoutEverywhere,
    onSuccess: () => {
      clearSession()
      navigate('/login')
    },
    onError: () => setConfirming(false),
  })

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="font-semibold">Sesje</h2>
      <p className="text-sm text-text-muted">
        Wylogowuje to konto na wszystkich urządzeniach, także na tym. Przydaje się po zgubieniu telefonu albo
        zalogowaniu na cudzym komputerze.
      </p>
      <Button size="sm" variant="secondary" className="self-start" onClick={() => setConfirming(true)}>
        Wyloguj wszędzie
      </Button>

      {logout.error && (
        <p role="alert" className="text-sm text-danger-400">
          {logout.error.message}
        </p>
      )}

      {isConfirming && (
        <ConfirmDialog
          title="Wylogować wszędzie?"
          message="Na każdym urządzeniu trzeba będzie zalogować się ponownie przez Discorda."
          confirmLabel="Wyloguj wszędzie"
          confirmingLabel="Wylogowywanie…"
          isConfirming={logout.isPending}
          onConfirm={() => logout.mutate()}
          onCancel={cancel}
        />
      )}
    </Card>
  )
}
