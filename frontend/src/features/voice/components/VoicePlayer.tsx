import { useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Badge } from '../../../components/ui/Badge'
import { Button } from '../../../components/ui/Button'
import { IconButton } from '../../../components/ui/IconButton'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { VoiceRecordingDetails, VoiceTrack } from '../../../services/voiceApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { canPlayOgg } from '../canPlayOgg'
import { useSyncedAudio } from '../hooks/useSyncedAudio'
import { useDeleteTrack } from '../hooks/useVoice'
import { formatPosition, mergeSpans, nextSpeechStart, toSpans, type Span } from '../timeline'
import { VoiceTimelineLane } from './VoiceTimelineLane'
import { WhoIsThisDialog } from './WhoIsThisDialog'

const rates = ['1', '1.25', '1.5', '2'] as const
const rateOptions = rates.map((id) => ({ id, label: `${id.replace('.', ',')}×` }))

interface VoicePlayerProps {
  details: VoiceRecordingDetails
  /** Asks the server for new file addresses once the old ones stop working. */
  refreshUrls: () => Promise<VoiceTrack[]>
}

/** Everybody's voice played together, with the "who spoke when" rows, muting, solo and the "Kto to jest?" choice. */
export function VoicePlayer({ details, refreshUrls }: VoicePlayerProps) {
  const { tracks } = details
  const canManage = useIsCoachOrManager()
  const audio = useSyncedAudio(tracks, refreshUrls)
  const [isSupported] = useState(canPlayOgg)
  const [naming, setNaming] = useState<string | null>(null)
  const [removing, setRemoving] = useState<VoiceTrack | null>(null)
  const removeTrack = useDeleteTrack()

  const gaps = toSpans(details.gaps)
  const lanes = new Map<string, Span[]>(tracks.map((track) => [track.id, toSpans(track.speech)]))
  const allSpeech = mergeSpans([...lanes.values()].flat())
  const totalMs = Math.max(1, audio.duration * 1000, ...gaps.map(([, end]) => end))
  const nextStart = nextSpeechStart(allSpeech, audio.position * 1000)
  const canPlay = isSupported && tracks.some((track) => track.url)
  const namedTrack = tracks.find((track) => track.id === naming)

  if (tracks.length === 0) {
    return <p className="text-sm text-text-muted">Nikt nic nie powiedział albo głosy zostały usunięte.</p>
  }

  return (
    <div className="flex min-w-0 flex-col gap-3">
      {!isSupported && <p className="text-sm text-warning-400">Zaktualizuj iOS, żeby odsłuchać.</p>}

      {canPlay && (
        <>
          <div className="flex flex-wrap items-center gap-2">
            <IconButton
              icon={audio.isPlaying ? 'pause' : 'play'}
              label={audio.isPlaying ? 'Pauza' : 'Odtwórz'}
              variant="primary"
              onClick={audio.isPlaying ? audio.pause : audio.play}
            />
            <span className="text-sm text-text tabular-nums">
              {formatPosition(audio.position)} / {formatPosition(audio.duration)}
            </span>
            <Button
              variant="secondary"
              disabled={nextStart === null}
              onClick={() => nextStart !== null && audio.seek(nextStart / 1000)}
            >
              Pomiń ciszę
            </Button>
            <SegmentedControl
              label="Szybkość"
              options={rateOptions}
              value={String(audio.rate) as (typeof rates)[number]}
              onChange={(id) => audio.setRate(Number(id))}
            />
            {audio.isBuffering && (
              <span role="status" className="text-xs text-text-muted">
                Wczytuję dźwięk…
              </span>
            )}
          </div>
          <input
            type="range"
            aria-label="Pozycja w nagraniu"
            aria-valuetext={formatPosition(audio.position)}
            min={0}
            max={Math.ceil(audio.duration)}
            step={1}
            value={Math.floor(audio.position)}
            onChange={(event) => audio.seek(Number(event.target.value))}
            className="h-11 w-full accent-primary-500"
          />
        </>
      )}

      <ul className="flex min-w-0 flex-col gap-3">
        {tracks.map((track) => {
          const isMuted = audio.muted.has(track.id)
          const isSolo = audio.solo.has(track.id)

          return (
            <li key={track.id} className="flex min-w-0 flex-col gap-1 lg:flex-row lg:items-center lg:gap-3">
              <div className="flex min-w-0 flex-wrap items-center gap-1 lg:w-80 lg:shrink-0">
                <div className="flex min-w-0 basis-full items-center gap-2">
                  <span className="min-w-0 truncate text-sm font-medium text-text" title={track.name}>
                    {track.name}
                  </span>
                  {track.isUnknown && <Badge tone="warning">Nieznana osoba</Badge>}
                </div>
                {canPlay && track.url && (
                  <>
                    <Button
                      size="sm"
                      variant={isMuted ? 'primary' : 'secondary'}
                      aria-pressed={isMuted}
                      aria-label={`Wycisz: ${track.name}`}
                      onClick={() => audio.toggleMute(track.id)}
                    >
                      Wycisz
                    </Button>
                    <Button
                      size="sm"
                      variant={isSolo ? 'primary' : 'secondary'}
                      aria-pressed={isSolo}
                      aria-label={`Solo: ${track.name}`}
                      title="Słychać tylko wybrane osoby"
                      onClick={() => audio.toggleSolo(track.id)}
                    >
                      Solo
                    </Button>
                  </>
                )}
                {canManage && (
                  <Button
                    size="sm"
                    variant={track.isUnknown ? 'primary' : 'ghost'}
                    onClick={() => setNaming(track.id)}
                  >
                    {track.isUnknown ? 'Kto to jest?' : 'Zmień osobę'}
                  </Button>
                )}
                {(canManage || track.isMine) && (
                  <IconButton
                    icon="trash"
                    label={`Usuń głos: ${track.name}`}
                    className="lg:h-9 lg:w-9"
                    onClick={() => setRemoving(track)}
                  />
                )}
              </div>
              <div className="min-w-0 flex-1">
                <VoiceTimelineLane
                  speech={lanes.get(track.id) ?? []}
                  gaps={gaps}
                  totalMs={totalMs}
                  progress={(audio.position * 1000) / totalMs}
                  onSeek={audio.seek}
                />
                {audio.broken.has(track.id) && (
                  <p role="alert" className="text-xs text-danger-400">
                    Nie udało się odtworzyć tego głosu.
                  </p>
                )}
              </div>
              {isSupported && audio.urls[track.id] && (
                <audio
                  ref={(element) => audio.register(track.id, element)}
                  src={audio.urls[track.id]}
                  preload="metadata"
                  onWaiting={() => audio.onWaiting(track.id)}
                  onCanPlay={() => audio.onCanPlay(track.id)}
                  onError={() => void audio.onError(track.id)}
                  onLoadedMetadata={() => audio.onLoadedMetadata(track.id)}
                  onEnded={() => audio.onEnded(track.id)}
                />
              )}
            </li>
          )
        })}
      </ul>

      {gaps.length > 0 && <p className="text-xs text-text-muted">Szare pola: bot był wtedy rozłączony.</p>}

      {namedTrack && <WhoIsThisDialog track={namedTrack} onClose={() => setNaming(null)} />}

      {removing && (
        <ConfirmDialog
          title="Usunąć ten głos?"
          message={`Głos (${removing.name}) zniknie z tego nagrania na zawsze.`}
          confirmLabel="Usuń"
          isConfirming={removeTrack.isPending}
          onConfirm={() => removeTrack.mutate(removing.id, { onSettled: () => setRemoving(null) })}
          onCancel={() => setRemoving(null)}
        />
      )}
    </div>
  )
}
