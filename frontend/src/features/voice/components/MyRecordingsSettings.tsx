import { useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { toast } from '../../../components/ui/toastStore'
import { useDeleteMyTracks, useVoiceStatus } from '../hooks/useVoice'

/** Removing one's own voice from every recording; shown only where recording exists. */
export function MyRecordingsSettings() {
  const { data: status } = useVoiceStatus()
  const remove = useDeleteMyTracks()
  const [isAsking, setIsAsking] = useState(false)

  if (!status?.isConfigured && !status?.hasRecordings) return null

  return (
    <Card className="flex flex-col items-start gap-3">
      <h2 className="text-base font-medium text-text">Nagrania rozmów</h2>
      <p className="text-sm text-text-muted">
        Możesz usunąć swój głos ze wszystkich nagrań. Głosy innych zostaną.
      </p>
      <Button variant="secondary" onClick={() => setIsAsking(true)}>
        Usuń moje nagrania
      </Button>

      {isAsking && (
        <ConfirmDialog
          title="Usunąć Twoje nagrania?"
          message="Twój głos zniknie ze wszystkich nagrań na zawsze."
          confirmLabel="Usuń"
          isConfirming={remove.isPending}
          onConfirm={() =>
            remove.mutate(undefined, {
              onSuccess: ({ deleted }) =>
                toast(deleted > 0 ? 'Usunięto Twoje nagrania.' : 'Nie ma nagrań z Twoim głosem.', {
                  tone: 'success',
                }),
              onSettled: () => setIsAsking(false),
            })
          }
          onCancel={() => setIsAsking(false)}
        />
      )}
    </Card>
  )
}
