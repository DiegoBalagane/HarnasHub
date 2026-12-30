import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { adminApi, type StorageOwnership } from '../../../services/adminApi'
import { useAdminStatus } from '../hooks/useAdminStatus'

const reasons: Record<Exclude<StorageOwnership, 'NotConfigured' | 'Owned'>, string> = {
  SharedBucket:
    'Z tego samego magazynu korzysta inna baza, czyli inne środowisko. Każde środowisko musi mieć własny magazyn (ustawienie S3__BucketName na serwerze).',
  UnknownFiles: 'W magazynie są pliki meczów, których ta baza nie zna. Mogą należeć do innego środowiska.',
  RestoredDatabase:
    'Baza wygląda na przywróconą z kopii. Pliki dodane po zrobieniu kopii wyglądają dla niej na niepotrzebne.',
  Unverified: 'Nie udało się sprawdzić, do kogo należy magazyn. Odśwież stronę za chwilę.',
}

/** Says that file clean-up is on hold and why, and lets a manager claim the bucket for this environment. */
export function StorageOwnershipWarning() {
  const { data } = useAdminStatus()
  const queryClient = useQueryClient()
  const [confirming, setConfirming] = useState(false)
  const claim = useMutation({
    mutationFn: adminApi.claimStorage,
    onSettled: () => {
      setConfirming(false)
      return queryClient.invalidateQueries({ queryKey: ['admin-status'] })
    },
  })
  const state = data?.storageOwnership

  if (!state || state === 'Owned' || state === 'NotConfigured') return null

  return (
    <Card className="flex max-w-3xl flex-col items-start gap-2 border border-danger-400">
      <h2 className="text-sm font-medium text-danger-400">
        Magazyn plików: sprzątanie i usuwanie plików wstrzymane
      </h2>
      <p role="alert" className="text-sm text-text">
        {reasons[state]}
      </p>
      <p className="text-xs text-text-muted">
        Aplikacja działa normalnie i niczego nie kasuje z magazynu, więc nic nie zginie.
      </p>
      {claim.isError && <p className="text-sm text-danger-400">{claim.error.message}</p>}
      {state !== 'Unverified' && (
        <Button variant="secondary" size="sm" onClick={() => setConfirming(true)}>
          Ten magazyn należy tylko do tego środowiska
        </Button>
      )}
      {confirming && (
        <ConfirmDialog
          title="Przypisać magazyn do tego środowiska?"
          message="Potwierdź dopiero po sprawdzeniu, że żadne inne środowisko nie używa tego magazynu. Pliki, których ta baza nie zna, zostaną skasowane przy najbliższym sprzątaniu i nie da się ich odzyskać."
          confirmLabel="Przypisz"
          confirmingLabel="Zapisywanie…"
          isConfirming={claim.isPending}
          onConfirm={() => claim.mutate()}
          onCancel={() => setConfirming(false)}
        />
      )}
    </Card>
  )
}
