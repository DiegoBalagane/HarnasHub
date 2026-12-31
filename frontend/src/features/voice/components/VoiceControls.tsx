import { useState } from 'react'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Field } from '../../../components/ui/Field'
import { Select } from '../../../components/ui/Input'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useStartRecording, useStopRecording, useVoiceStatus } from '../hooks/useVoice'
import { startedLabel } from '../labels'

/** What the bot is doing now; Coach/Manager also start and stop it here. Nothing without a configured bot. */
export function VoiceControls() {
  const canManage = useIsCoachOrManager()
  const { data: status } = useVoiceStatus({ watchChannels: canManage })
  const start = useStartRecording()
  const stop = useStopRecording()
  const [picked, setPicked] = useState('')

  if (!status?.isConfigured) return null

  const { recording, channels } = status
  // The fullest channel is where the team most likely sits.
  const fullest = [...channels].sort((a, b) => b.membersOnChannel - a.membersOnChannel)[0]
  const channelId = channels.some((channel) => channel.id === picked) ? picked : (fullest?.id ?? '')

  return (
    <Card className="flex flex-col gap-3">
      {recording ? (
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex min-w-0 flex-wrap items-center gap-2 text-sm text-text">
            <Badge tone="danger">Trwa nagrywanie</Badge>
            <span className="break-words">
              Kanał {recording.channelName}, od {startedLabel(recording.startedAtUtc)}
            </span>
          </div>
          {canManage && (
            <Button variant="danger" isLoading={stop.isPending} onClick={() => stop.mutate()}>
              Zatrzymaj
            </Button>
          )}
        </div>
      ) : (
        <p className="text-sm text-text-muted">
          Żeby nagrać rozmowę, wejdź na kanał głosowy i wpisz na Discordzie /startharnas.
        </p>
      )}

      {!recording && canManage && channels.length > 0 && (
        <div className="flex flex-wrap items-end gap-2">
          <Field label="Kanał" className="min-w-48 flex-1">
            {(control) => (
              <Select {...control} value={channelId} onChange={(event) => setPicked(event.target.value)}>
                {channels.map((channel) => (
                  <option key={channel.id} value={channel.id}>
                    {channel.name} ({channel.membersOnChannel})
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Button
            isLoading={start.isPending}
            disabled={!status.isConnected || !channelId}
            onClick={() => start.mutate(channelId)}
          >
            Nagrywaj
          </Button>
        </div>
      )}

      {canManage && status.problem && <p className="text-sm text-warning-400">{status.problem}</p>}
    </Card>
  )
}
