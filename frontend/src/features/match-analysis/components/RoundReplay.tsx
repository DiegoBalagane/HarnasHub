import { memo, useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { REPLAY_SETTINGS } from '../../../constants'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { BoardSource, ReplaySource, RoundReplay as RoundReplayData } from '../../../services/replayApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useCreateBoardFromRound, useRoundReplay } from '../hooks/useRoundReplay'
import { useReplayPlayback } from '../hooks/useReplayPlayback'
import { endReasonLabels } from '../labels'
import { ReplayCanvas } from './ReplayCanvas'
import { ReplayControls } from './ReplayControls'
import { ReplayKillFeed } from './ReplayKillFeed'
import { Button } from '../../../components/ui/Button'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'

interface RoundReplayProps {
  source: ReplaySource
  /** Match result id, opponent demo id or pro demo id, depending on `source`. */
  sourceId: string
  roundNumber: number
  /** The side a pro demo round is studied from. */
  side?: MapSide
  /** When given, previous/next round buttons are shown. */
  onRoundChange?: (roundNumber: number) => void
  /** Offers to play the following round by itself once one has played out. */
  autoAdvance?: boolean
}

const statusMessages = {
  UncalibratedMap: 'Mapa niekalibrowana — pozycje niedostępne. Poniżej tylko przebieg zabójstw.',
  NotRecorded:
    'Ta demka została przeanalizowana bez pozycji graczy — dołącz ją ponownie, aby odtworzyć rundę na radarze.',
} as const

function isTypingTarget(target: EventTarget | null): boolean {
  return (
    target instanceof HTMLElement &&
    ['INPUT', 'SELECT', 'TEXTAREA'].includes(target.tagName) &&
    target.getAttribute('type') !== 'range'
  )
}

/** Loads one round and renders its player; round navigation lives outside the player so playback state resets per round. */
export function RoundReplay({
  source,
  sourceId,
  roundNumber,
  side,
  onRoundChange,
  autoAdvance,
}: RoundReplayProps) {
  const { data, isLoading, error } = useRoundReplay(source, sourceId, roundNumber, side)
  // Held here, above the per-round player, so the chosen speed survives a round change.
  const [speed, setSpeed] = useState(1)
  const [playNext, setPlayNext] = useState(true)
  // The round reached by auto-advance, which starts playing by itself.
  const [autoPlayedRound, setAutoPlayedRound] = useState<number | null>(null)
  const canAdvance =
    autoAdvance &&
    playNext &&
    onRoundChange !== undefined &&
    data !== undefined &&
    roundNumber < data.roundsCount
  const advance = useCallback(() => {
    setAutoPlayedRound(roundNumber + 1)
    onRoundChange?.(roundNumber + 1)
  }, [roundNumber, onRoundChange])
  const goTo = (next: number) => {
    setAutoPlayedRound(null)
    onRoundChange?.(next)
  }

  return (
    <div className="flex flex-col gap-3">
      {onRoundChange && (
        <div className="flex items-center justify-between gap-2 text-sm sm:justify-start">
          <Button variant="secondary" disabled={roundNumber <= 1} onClick={() => goTo(roundNumber - 1)}>
            ← Poprzednia
          </Button>
          <span className="font-medium whitespace-nowrap">Runda {roundNumber}</span>
          <Button
            variant="secondary"
            disabled={data !== undefined && roundNumber >= data.roundsCount}
            onClick={() => goTo(roundNumber + 1)}
          >
            Następna →
          </Button>
        </div>
      )}
      {autoAdvance && onRoundChange && (
        <label className="flex min-h-11 items-center gap-3 text-sm text-text-muted">
          <input
            type="checkbox"
            className="h-5 w-5 shrink-0 accent-primary-500"
            checked={playNext}
            onChange={(event) => setPlayNext(event.target.checked)}
          />
          Po końcu rundy włącz następną
        </label>
      )}
      {isLoading && <SectionLoading label="Ładowanie rundy…" compact />}
      {error && <SectionError message={error.message} compact />}
      {data && (
        <ReplayPlayer
          key={`${source}-${sourceId}-${roundNumber}`}
          replay={data}
          source={source}
          sourceId={sourceId}
          speed={speed}
          onSpeedChange={setSpeed}
          autoPlay={autoPlayedRound === roundNumber}
          onPlayedOut={canAdvance ? advance : undefined}
        />
      )}
    </div>
  )
}

interface ReplayPlayerProps {
  replay: RoundReplayData
  source: ReplaySource
  sourceId: string
  speed: number
  onSpeedChange: (speed: number) => void
  autoPlay: boolean
  /** Called shortly after the round has played to its end. */
  onPlayedOut?: () => void
}

/** The 2D player itself: radar canvas, controls with space/←/→ shortcuts, kill feed and "board from this round". */
const ReplayPlayer = memo(function ReplayPlayer({
  replay,
  source,
  sourceId,
  speed,
  onSpeedChange,
  autoPlay,
  onPlayedOut,
}: ReplayPlayerProps) {
  const playback = useReplayPlayback(replay.durationSeconds, speed, autoPlay)
  const { second, ended, togglePlay, seek, timeRef } = playback
  const canManage = useIsCoachOrManager()
  // A pro round has no team of ours: the outlined side is the one being studied.
  const isPro = source === 'ProDemo'
  const hasPositions = replay.positionsStatus === 'Available' && replay.mapName !== null

  useEffect(() => {
    if (!ended || !onPlayedOut) return
    const timer = setTimeout(onPlayedOut, REPLAY_SETTINGS.nextRoundDelayMs)
    return () => clearTimeout(timer)
  }, [ended, onPlayedOut])

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (isTypingTarget(event.target)) return
      const step = event.shiftKey ? REPLAY_SETTINGS.fastSeekStepSeconds : REPLAY_SETTINGS.seekStepSeconds
      if (event.code === 'Space') {
        // A focused button keeps its own space press.
        if (event.target instanceof HTMLElement && event.target.closest('button, a')) return
        event.preventDefault()
        togglePlay()
      } else if (event.key === 'ArrowLeft') {
        event.preventDefault()
        seek(Math.floor(timeRef.current) - step)
      } else if (event.key === 'ArrowRight') {
        event.preventDefault()
        seek(Math.floor(timeRef.current) + step)
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [togglePlay, seek, timeRef])

  return (
    <div className="flex flex-col gap-3">
      <p className="text-xs text-text-subtle">
        {replay.mapName ?? 'nieznana mapa'} · wygrana {replay.winnerSide ?? '?'} (
        {endReasonLabels[replay.endReason]})
        {replay.ourSide ? ` · ${isPro ? 'badana strona' : 'my'}: ${replay.ourSide}` : ''}
        <span className="hidden lg:inline"> · skróty: spacja, ←/→ (Shift = 5 s)</span>
      </p>
      {replay.positionsStatus !== 'Available' && (
        <p className="rounded-xl bg-warning-500/10 p-3 text-sm text-warning-300">
          {statusMessages[replay.positionsStatus]}
        </p>
      )}
      <ReplayControls
        second={second}
        durationSeconds={replay.durationSeconds}
        playing={playback.playing}
        speed={speed}
        onTogglePlay={togglePlay}
        onSeek={seek}
        onSpeedChange={onSpeedChange}
      />
      <div className="grid gap-3 md:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
        {hasPositions ? (
          // The radar is square, so capping its width keeps the whole map on a laptop screen.
          <div className="mx-auto w-full max-w-[max(20rem,calc(100dvh-18rem))]">
            <ReplayCanvas replay={replay} mapName={replay.mapName as string} subscribe={playback.subscribe} />
            <p className="mt-1 text-xs text-text-subtle">
              Koło — T, kwadrat — CT, biała obwódka — {isPro ? 'badana strona' : 'my'}.
            </p>
          </div>
        ) : (
          <div className="hidden md:block" />
        )}
        <ReplayKillFeed replay={replay} second={second} onSeek={seek} />
      </div>
      {canManage && hasPositions && source !== 'ProDemo' && (
        <BoardFromRound
          source={source}
          sourceId={sourceId}
          roundNumber={replay.roundNumber}
          timeRef={timeRef}
        />
      )}
    </div>
  )
})

/** "Board from this round": saves the moment on screen as an analysis board. */
function BoardFromRound({
  source,
  sourceId,
  roundNumber,
  timeRef,
}: {
  source: BoardSource
  sourceId: string
  roundNumber: number
  timeRef: { readonly current: number }
}) {
  const createBoard = useCreateBoardFromRound(source, sourceId, roundNumber)

  return (
    <div className="flex flex-wrap items-center gap-3 text-sm">
      <Button
        variant="secondary"
        isLoading={createBoard.isPending}
        onClick={() => createBoard.mutate(Math.floor(timeRef.current))}
      >
        Utwórz tablicę analizy z tej rundy
      </Button>
      {createBoard.isSuccess && (
        <Link
          to={`/playbook?map=${createBoard.data.mapName}&tab=boards`}
          className="text-success-400 hover:underline"
        >
          Zapisano „{createBoard.data.title}” — otwórz tablice
        </Link>
      )}
      {createBoard.isError && <span className="text-danger-400">{createBoard.error.message}</span>}
    </div>
  )
}
