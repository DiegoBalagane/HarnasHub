import { useState } from 'react'
import { Modal } from '../../../components/Modal'
import { AsyncContent } from '../../../components/ui/AsyncContent'
import { Button } from '../../../components/ui/Button'
import { Checkbox } from '../../../components/ui/Toggle'
import type { VoiceRecording } from '../../../services/voiceApi'
import { useResults } from '../../results/hooks/useResults'
import { useUpdateRecording } from '../hooks/useVoice'

/** How many of the newest matches are offered; a recording is gone after a month anyway. */
const RECENT_MATCHES = 20

/** Ticks the matches (maps of a series) a recording belongs to. */
export function PinMatchesDialog({ recording, onClose }: { recording: VoiceRecording; onClose: () => void }) {
  const results = useResults()
  const update = useUpdateRecording()
  const [selected, setSelected] = useState<ReadonlySet<string>>(() => new Set(recording.linkedMatchIds))

  return (
    <Modal title="Przypnij do meczu" onClose={onClose}>
      <AsyncContent
        isLoading={results.isPending}
        isError={results.isLoadingError}
        errorMessage="Nie udało się pobrać meczów."
        onRetry={() => void results.refetch()}
      >
        {() => {
          const all = results.data ?? []
          // Deleted matches cannot be pinned again, so they drop out on saving.
          const offered = all.filter((match, index) => index < RECENT_MATCHES || selected.has(match.id))

          return (
            <form
              className="flex flex-col gap-3"
              onSubmit={(event) => {
                event.preventDefault()
                const linkedMatchIds = all.filter((match) => selected.has(match.id)).map((match) => match.id)
                update.mutate({ id: recording.id, linkedMatchIds }, { onSuccess: onClose })
              }}
            >
              {offered.length === 0 && (
                <p className="text-sm text-text-muted">Nie ma jeszcze żadnego meczu.</p>
              )}
              <div className="flex max-h-[50dvh] flex-col overflow-y-auto">
                {offered.map((match) => (
                  <Checkbox
                    key={match.id}
                    label={`${new Date(match.playedAtUtc).toLocaleDateString('pl-PL')} · ${match.opponent}${
                      match.mapName ? ` · ${match.mapName}` : ''
                    }`}
                    checked={selected.has(match.id)}
                    onChange={(event) => {
                      const next = new Set(selected)
                      if (event.target.checked) next.add(match.id)
                      else next.delete(match.id)
                      setSelected(next)
                    }}
                  />
                ))}
              </div>
              <div className="flex justify-end">
                <Button type="submit" isLoading={update.isPending}>
                  Zapisz
                </Button>
              </div>
            </form>
          )
        }}
      </AsyncContent>
    </Modal>
  )
}
