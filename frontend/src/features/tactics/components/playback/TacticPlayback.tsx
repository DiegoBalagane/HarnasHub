import { useEffect, useMemo, useRef, useState, type ReactNode, type TouchEvent } from 'react'
import { Button } from '../../../../components/ui/Button'
import { IconButton } from '../../../../components/ui/IconButton'
import type { MapSide } from '../../../../services/mapStrategyApi'
import type { MapName } from '../../../../services/nadesApi'
import type { TacticContent, TacticPoint } from '../../../../services/tacticsApi'
import { useReplayPlayback } from '../../../match-analysis/hooks/useReplayPlayback'
import {
  buildTimeline,
  roundSecond,
  progressAt,
  stepAt,
  timelineDuration,
} from '../../playback/tacticTimeline'
import { formatRoundTime } from '../import/demoImport'
import { radarLayout } from './radarLayout'
import { StepDetails } from './StepDetails'
import { StepStrip } from './StepStrip'
import { TacticRadar } from './TacticRadar'

/** What the player shows: a saved tactic or one built from demos. */
export type PlaybackContent = TacticContent & { mapName: MapName; side: MapSide }

interface TacticPlaybackProps {
  content: PlaybackContent
  /** Slots of the signed-in member, marked "TY". */
  mySlots?: readonly number[]
  stepIndex: number
  onStepChange: (index: number) => void
  playerNames?: ReadonlyMap<number, string>
  pointDetail?: (point: TacticPoint) => string | null
  /** Shown under the step's details. */
  children?: ReactNode
}

const SWIPE_PIXELS = 50
const noSlots: readonly number[] = []

/** Keys meant for a control, a tab bar or a dialog in front are left alone. */
function isBusyTarget(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) return false
  if (['INPUT', 'SELECT', 'TEXTAREA'].includes(target.tagName)) return target.getAttribute('type') !== 'range'
  return !!target.closest('[role="tablist"], [role="radiogroup"], dialog')
}

/** A tactic played step by step: radar, controls and who does what. It gets everything it shows from its caller. */
export function TacticPlayback({
  content,
  mySlots = noSlots,
  stepIndex,
  onStepChange,
  playerNames,
  pointDetail,
  children,
}: TacticPlaybackProps) {
  const { mapName, side, players, steps } = content
  const timeline = useMemo(() => buildTimeline(steps), [steps])
  const duration = timelineDuration(timeline)
  const [speed, setSpeed] = useState(1)
  const { second, playing, togglePlay, seek, subscribe, timeRef } = useReplayPlayback(duration, speed)
  const [selectedSlot, setSelectedSlot] = useState<number | null>(null)
  const [isStill] = useState(() => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false)
  const index = Math.min(steps.length - 1, Math.max(0, stepIndex))

  // The step is the caller's; the clock follows it, and reports when it moves on to another one.
  const reported = useRef(index)
  const onStepChangeRef = useRef(onStepChange)
  useEffect(() => {
    onStepChangeRef.current = onStepChange
  })
  useEffect(() => {
    reported.current = index
    if (stepAt(timeline, timeRef.current) !== index) seek(timeline[index].start)
  }, [index, timeline, timeRef, seek])
  useEffect(
    () =>
      subscribe((t) => {
        const now = stepAt(timeline, t)
        if (now === reported.current) return
        reported.current = now
        onStepChangeRef.current(now)
      }),
    [subscribe, timeline],
  )

  const goTo = (next: number) => {
    const target = timeline[Math.min(steps.length - 1, Math.max(0, next))]
    seek(target.start)
  }
  const keys = useRef({ previous: () => {}, next: () => {}, toggle: () => {} })
  useEffect(() => {
    keys.current = { previous: () => goTo(index - 1), next: () => goTo(index + 1), toggle: togglePlay }
  })
  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      // Shift + arrows belong to the caller.
      if (event.defaultPrevented || event.shiftKey || event.ctrlKey || event.metaKey || event.altKey) return
      if (isBusyTarget(event.target)) return

      if (event.code === 'Space') {
        // A focused button keeps its own space press.
        if (event.target instanceof HTMLElement && event.target.closest('button, a, summary')) return
        event.preventDefault()
        keys.current.toggle()
      } else if (event.key === 'ArrowLeft') {
        event.preventDefault()
        keys.current.previous()
      } else if (event.key === 'ArrowRight') {
        event.preventDefault()
        keys.current.next()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [])

  const swipeStart = useRef<{ x: number; y: number } | null>(null)
  function handleTouchEnd(event: TouchEvent) {
    const start = swipeStart.current
    swipeStart.current = null
    if (!start) return
    const dx = event.changedTouches[0].clientX - start.x
    const dy = event.changedTouches[0].clientY - start.y
    if (Math.abs(dx) < SWIPE_PIXELS || Math.abs(dx) < Math.abs(dy) * 2) return
    goTo(index + (dx < 0 ? 1 : -1))
  }

  const toggleSlot = (slot: number) => setSelectedSlot((current) => (current === slot ? null : slot))
  const clockSecond = roundSecond(steps, index, progressAt(timeline, index, second))

  return (
    <div {...radarLayout(mapName, '20rem')}>
      <div className="mx-auto flex w-full max-w-3xl min-w-0 flex-col gap-2">
        <TacticRadar
          mapName={mapName}
          side={side}
          players={players}
          steps={steps}
          stepIndex={index}
          timeline={timeline}
          subscribe={subscribe}
          mySlots={mySlots}
          selectedSlot={selectedSlot}
          onSelectSlot={toggleSlot}
          isStill={isStill}
        />
        <div className="flex flex-wrap items-center gap-1">
          <IconButton
            icon="chevronLeft"
            label="Poprzedni moment"
            variant="secondary"
            disabled={index === 0}
            onClick={() => goTo(index - 1)}
          />
          <Button onClick={togglePlay}>{playing ? 'Pauza' : 'Odtwórz'}</Button>
          <IconButton
            icon="chevronRight"
            label="Następny moment"
            variant="secondary"
            disabled={index === steps.length - 1}
            onClick={() => goTo(index + 1)}
          />
          <input
            type="range"
            aria-label="Przewijanie taktyki"
            aria-valuetext={`Moment ${index + 1} z ${steps.length}`}
            min={0}
            max={duration}
            step={1}
            value={second}
            onChange={(event) => seek(Number(event.target.value))}
            // On a phone the slider gets a row of its own.
            className="order-last h-11 min-w-0 basis-full accent-primary-500 sm:order-none sm:flex-1 sm:basis-24"
          />
          {clockSecond !== null && (
            <span className="text-sm tabular-nums text-text-muted">{formatRoundTime(clockSecond)}</span>
          )}
          <Button
            variant="ghost"
            aria-label={`Szybkość odtwarzania ${speed}x, zmień`}
            onClick={() => setSpeed(speed === 1 ? 2 : 1)}
          >
            {speed}x
          </Button>
        </div>
      </div>

      <div className="flex min-w-0 flex-col gap-3 lg:max-h-[calc(var(--radar-h)+3.25rem)] lg:overflow-y-auto">
        <StepStrip steps={steps} stepIndex={index} onSelect={goTo} className="shrink-0 lg:flex-wrap" />
        <div
          onTouchStart={(event) => {
            swipeStart.current = { x: event.touches[0].clientX, y: event.touches[0].clientY }
          }}
          onTouchEnd={handleTouchEnd}
        >
          <StepDetails
            mapName={mapName}
            side={side}
            players={players}
            steps={steps}
            stepIndex={index}
            mySlots={mySlots}
            selectedSlot={selectedSlot}
            onSelectSlot={toggleSlot}
            playerNames={playerNames}
            pointDetail={pointDetail}
          />
        </div>
        {children}
      </div>
    </div>
  )
}
