import type { GrenadeType } from '../../../services/nadesApi'
import type { TacticStep } from '../../../services/tacticsApi'
import type { RadarPoint } from '../../nades/throwPoints'

// Playback is shortened: a round lasts up to two minutes and only the changes matter on the radar.
const UNTIMED_STEP_SECONDS = 5
const MIN_STEP_SECONDS = 3
const MAX_STEP_SECONDS = 10
const PLAYBACK_RATIO = 0.5
export const FLIGHT_SECONDS = 1.2
const LATEST_THROW_START = 0.7
/** Gap between the throws of a step when their times are unknown. */
const UNTIMED_THROW_GAP_SECONDS = 1
/** How long a cloud stays on the map, in round seconds. */
const cloudSeconds: Partial<Record<GrenadeType, number>> = { Smoke: 18, Molotov: 7 }

/** Where a step sits on the playback clock, in whole seconds. */
export interface TimelineStep {
  start: number
  duration: number
}

const clamp = (value: number, min: number, max: number) => Math.min(max, Math.max(min, value))

export function buildTimeline(steps: readonly TacticStep[]): TimelineStep[] {
  let start = 0
  return steps.map((step, index) => {
    const next = steps[index + 1]?.second
    const duration =
      step.second === null || next === null || next === undefined
        ? UNTIMED_STEP_SECONDS
        : clamp(Math.round((next - step.second) * PLAYBACK_RATIO), MIN_STEP_SECONDS, MAX_STEP_SECONDS)
    const entry = { start, duration }
    start += duration
    return entry
  })
}

export function timelineDuration(timeline: readonly TimelineStep[]): number {
  const last = timeline[timeline.length - 1]
  return last ? last.start + last.duration : 0
}

/** The step on screen at time `t`; the very end still belongs to the last one. */
export function stepAt(timeline: readonly TimelineStep[], t: number): number {
  let index = 0
  while (index + 1 < timeline.length && t >= timeline[index + 1].start) index += 1
  return index
}

/** 0 at the start of a step, 1 at its end. */
export function progressAt(timeline: readonly TimelineStep[], index: number, t: number): number {
  const step = timeline[index]
  return step ? clamp((t - step.start) / step.duration, 0, 1) : 0
}

/** Round time shown for a moment of a step; null when the step has no time. */
export function roundSecond(steps: readonly TacticStep[], index: number, progress: number): number | null {
  const from = steps[index]?.second ?? null
  const to = steps[index + 1]?.second ?? null
  if (from === null) return null
  return to === null ? from : from + (to - from) * progress
}

/** The way a player goes during a step: where they stand, the waypoints and, when they are still there, their spot in
 * the next step. The last step has no way. Empty when the player is not on the map. */
export function playerRoute(steps: readonly TacticStep[], index: number, slot: number): RadarPoint[] {
  const position = steps[index]?.positions.find((candidate) => candidate.slot === slot)
  if (!position) return []

  const route: RadarPoint[] = [{ x: position.x, y: position.y }]
  const next = steps[index + 1]
  if (!next) return route

  for (let i = 0; i + 1 < position.path.length; i += 2) {
    route.push({ x: position.path[i], y: position.path[i + 1] })
  }
  const target = next.positions.find((candidate) => candidate.slot === slot)
  if (target) route.push({ x: target.x, y: target.y })
  return route
}

/** The spot at `fraction` of a route's length. */
export function pointAlong(route: readonly RadarPoint[], fraction: number): RadarPoint {
  const lengths = route.slice(1).map((point, i) => Math.hypot(point.x - route[i].x, point.y - route[i].y))
  let left = lengths.reduce((sum, length) => sum + length, 0) * clamp(fraction, 0, 1)

  for (let i = 0; i < lengths.length; i += 1) {
    if (left <= lengths[i] && lengths[i] > 0) {
      const part = left / lengths[i]
      return {
        x: route[i].x + (route[i + 1].x - route[i].x) * part,
        y: route[i].y + (route[i + 1].y - route[i].y) * part,
      }
    }
    left -= lengths[i]
  }
  return route[route.length - 1]
}

/** Where a player is during a step; null when they are not on the map, also after their way ends without a spot in the
 * next step. */
export function playerAt(
  steps: readonly TacticStep[],
  index: number,
  slot: number,
  progress: number,
): RadarPoint | null {
  const route = playerRoute(steps, index, slot)
  if (route.length === 0) return null

  const next = steps[index + 1]
  if (progress >= 1 && next && !next.positions.some((position) => position.slot === slot)) return null
  return pointAlong(route, progress)
}

/** When each throw of a step leaves the hand, in playback seconds from the start of the step. */
export function throwStarts(
  steps: readonly TacticStep[],
  timeline: readonly TimelineStep[],
  index: number,
): number[] {
  const step = steps[index]
  const { duration } = timeline[index]
  const nextSecond = steps[index + 1]?.second ?? null
  const latest = Math.max(0, Math.min(duration * LATEST_THROW_START, duration - FLIGHT_SECONDS))
  let untimed = 0

  return step.throws.map((grenade) => {
    if (grenade.second === null || step.second === null) {
      return Math.min(latest, untimed++ * UNTIMED_THROW_GAP_SECONDS)
    }
    const since = grenade.second - step.second
    const span = nextSecond === null ? 0 : nextSecond - step.second
    return clamp(span > 0 ? (since / span) * duration : since * PLAYBACK_RATIO, 0, latest)
  })
}

/** How far a flight is `elapsed` playback seconds after the start of its step; null before the throw. */
export function flightProgress(start: number, elapsed: number): number | null {
  return elapsed < start ? null : Math.min(1, (elapsed - start) / FLIGHT_SECONDS)
}

/** A smoke or fire on the map. */
export interface Cloud {
  id: string
  type: GrenadeType
  x: number
  y: number
  /** Round second it is gone; null when it lasts as long as its step is shown. */
  until: number | null
  /** The throw of the shown step that makes it; null for one left from an earlier step. */
  throwIndex: number | null
}

/** Clouds that can be seen during a step: its own and those of earlier steps that have not faded. Without times a cloud
 * stays in its own step only. */
export function cloudsOf(steps: readonly TacticStep[], index: number): Cloud[] {
  const start = steps[index]?.second ?? null

  return steps.slice(0, index + 1).flatMap((step, stepIndex) =>
    step.throws.flatMap((grenade, throwIndex) => {
      const lasts = cloudSeconds[grenade.type]
      if (lasts === undefined) return []

      const isOwn = stepIndex === index
      const until = grenade.second === null ? null : grenade.second + lasts
      if (!isOwn && (until === null || start === null || until <= start)) return []

      return [
        {
          id: `${stepIndex}:${throwIndex}`,
          type: grenade.type,
          x: grenade.landX,
          y: grenade.landY,
          until,
          throwIndex: isOwn ? throwIndex : null,
        },
      ]
    }),
  )
}
