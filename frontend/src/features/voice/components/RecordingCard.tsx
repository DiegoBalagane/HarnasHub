import { useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { AsyncContent } from '../../../components/ui/AsyncContent'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import type { VoiceRecording } from '../../../services/voiceApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useDeleteRecording, useUpdateRecording, useVoiceRecording } from '../hooks/useVoice'
import { expiryLabel, startedLabel } from '../labels'
import { PinMatchesDialog } from './PinMatchesDialog'
import { VoicePlayer } from './VoicePlayer'

/** The tracks of an opened recording, loaded only then. */
function OpenedRecording({ id }: { id: string }) {
  const query = useVoiceRecording(id)

  return (
    <AsyncContent
      isLoading={query.isPending}
      isError={query.isLoadingError}
      errorMessage="Nie udało się wczytać nagrania."
      onRetry={() => void query.refetch()}
    >
      {() => (
        <VoicePlayer
          details={query.data!}
          refreshUrls={async () => {
            const fresh = await query.refetch({ throwOnError: true })
            return fresh.data?.tracks ?? []
          }}
        />
      )}
    </AsyncContent>
  )
}

interface RecordingCardProps {
  recording: VoiceRecording
  isOpen: boolean
  onToggle: () => void
}

/** One recording: when and with whom, what happens to it, and the player once opened. */
export function RecordingCard({ recording, isOpen, onToggle }: RecordingCardProps) {
  const canManage = useIsCoachOrManager()
  const update = useUpdateRecording()
  const remove = useDeleteRecording()
  const [dialog, setDialog] = useState<'pin' | 'delete' | null>(null)
  const isRunning = recording.status === 'Recording' || recording.status === 'Finalizing'
  const expiry = expiryLabel(recording)

  return (
    <li>
      <Card className="flex flex-col gap-3">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div className="min-w-0 flex-1 basis-full sm:basis-60">
            <h3 className="text-base font-medium break-words text-text">
              {startedLabel(recording.startedAtUtc)}
              {recording.opponent && ` · ${recording.opponent}`}
            </h3>
            <p className="text-sm break-words text-text-muted">
              Kanał {recording.channelName}
              {recording.people.length > 0 && ` · ${recording.people.join(', ')}`}
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {recording.status === 'Recording' && <Badge tone="danger">Trwa nagrywanie</Badge>}
            {recording.status === 'Finalizing' && <Badge tone="info">Składam nagranie…</Badge>}
            {recording.keepForever && <Badge tone="success">Zachowane</Badge>}
            {expiry && <Badge>{expiry}</Badge>}
          </div>
        </div>

        {recording.status === 'Failed' && (
          <p className="text-sm text-warning-400">Nie udało się zapisać całego nagrania.</p>
        )}
        {recording.status === 'Ready' && recording.hasQualityIssues && (
          <p className="text-sm text-warning-400">Są braki w dźwięku.</p>
        )}

        <div className="flex flex-wrap items-center gap-2">
          {!isRunning && (
            <Button size="sm" aria-expanded={isOpen} onClick={onToggle}>
              {isOpen ? 'Zwiń' : 'Odsłuchaj'}
            </Button>
          )}
          {canManage && (
            <>
              <Button
                size="sm"
                variant="secondary"
                isLoading={update.isPending}
                onClick={() => update.mutate({ id: recording.id, keepForever: !recording.keepForever })}
              >
                {recording.keepForever ? 'Nie zachowuj' : 'Zachowaj'}
              </Button>
              <Button size="sm" variant="secondary" onClick={() => setDialog('pin')}>
                Przypnij do meczu
              </Button>
              {!isRunning && (
                <Button size="sm" variant="ghost" onClick={() => setDialog('delete')}>
                  Usuń
                </Button>
              )}
            </>
          )}
        </div>

        {isOpen && !isRunning && <OpenedRecording id={recording.id} />}
      </Card>

      {dialog === 'pin' && <PinMatchesDialog recording={recording} onClose={() => setDialog(null)} />}
      {dialog === 'delete' && (
        <ConfirmDialog
          title="Usunąć całe nagranie?"
          message="Zniknie dla całej drużyny i nie da się go odzyskać."
          confirmLabel="Usuń"
          isConfirming={remove.isPending}
          onConfirm={() => remove.mutate(recording.id, { onSettled: () => setDialog(null) })}
          onCancel={() => setDialog(null)}
        />
      )}
    </li>
  )
}
