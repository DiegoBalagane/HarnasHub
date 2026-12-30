import type { NadeEntry } from '../../../../services/nadesApi'
import type {
  EconomyType,
  TacticDetail,
  TacticPlayer,
  TacticPoint,
  TacticStep,
  TacticStepPosition,
  TacticThrow,
  UpdateTacticPayload,
} from '../../../../services/tacticsApi'
import type { RadarPoint } from '../../../nades/throwPoints'

// The editor's copy of a tactic. Steps, throws and points get keys local to the editor, since the API sends no ids.

export const MAX_STEPS = 20
export const MAX_THROWS_PER_STEP = 10
export const MAX_THROWS = 40
export const MAX_POINTS = 100
export const MAX_PURPOSE_LENGTH = 200

export type DraftThrow = TacticThrow & { key: string }
export type DraftPoint = TacticPoint & { key: string }
export type DraftStep = Omit<TacticStep, 'throws' | 'points'> & {
  key: string
  throws: DraftThrow[]
  points: DraftPoint[]
}

export interface TacticDraft {
  name: string
  economy: EconomyType
  note: string
  players: TacticPlayer[]
  steps: DraftStep[]
}

const withKey = <T extends object>(item: T) => ({ ...item, key: crypto.randomUUID() })

function withoutKey<T extends { key: string }>(item: T): Omit<T, 'key'> {
  const { key: _key, ...rest } = item
  return rest
}

export function toDraft({ name, economy, note, players, steps }: TacticDetail): TacticDraft {
  return {
    name,
    economy,
    note: note ?? '',
    players,
    steps: steps.map((step) =>
      withKey({ ...step, throws: step.throws.map(withKey), points: step.points.map(withKey) }),
    ),
  }
}

export function toPayload({ name, economy, note, players, steps }: TacticDraft): UpdateTacticPayload {
  return {
    name,
    economy,
    note: note || null,
    players,
    steps: steps.map((step) => ({
      ...withoutKey(step),
      throws: step.throws.map(withoutKey),
      points: step.points.map(withoutKey),
    })),
  }
}

/** What stops the draft from being saved; null when nothing does. */
export function draftProblem({ name, steps }: TacticDraft): string | null {
  if (name.trim() === '') return 'Wpisz nazwę taktyki.'

  let latest = 0
  for (const [index, step] of steps.entries()) {
    if (step.title.trim() === '') return `Moment ${index + 1} musi mieć tytuł.`
    if (step.second === null) continue
    if (step.second < latest) return `Moment ${index + 1} nie może być wcześniejszy niż poprzedni.`
    latest = step.second
  }
  return null
}

const updateStepAt = (draft: TacticDraft, index: number, update: (step: DraftStep) => DraftStep) => ({
  ...draft,
  steps: draft.steps.map((step, i) => (i === index ? update(step) : step)),
})

export const updateStep = (draft: TacticDraft, index: number, changes: Partial<DraftStep>): TacticDraft =>
  updateStepAt(draft, index, (step) => ({ ...step, ...changes }))

export const updatePlayer = (
  draft: TacticDraft,
  slot: number,
  changes: Partial<TacticPlayer>,
): TacticDraft => ({
  ...draft,
  players: draft.players.map((player) => (player.slot === slot ? { ...player, ...changes } : player)),
})

/** Forgets the drawn ways of the given steps: they led to spots that are no longer next. */
function clearPaths(steps: DraftStep[], indexes: number[], slot?: number): DraftStep[] {
  return steps.map((step, i) =>
    indexes.includes(i)
      ? {
          ...step,
          positions: step.positions.map((position) =>
            (slot === undefined || position.slot === slot) && position.path.length > 0
              ? { ...position, path: [] }
              : position,
          ),
        }
      : step,
  )
}

/** Puts a player on the radar or moves them; the ways to and from the spot become straight lines. */
export function setPosition(draft: TacticDraft, index: number, slot: number, spot: RadarPoint): TacticDraft {
  const moved = updateStepAt(draft, index, (step) => ({
    ...step,
    positions: step.positions.some((position) => position.slot === slot)
      ? step.positions.map((position) => (position.slot === slot ? { ...position, ...spot } : position))
      : [...step.positions, { slot, ...spot, path: [], isRotation: false, note: null }],
  }))
  return { ...moved, steps: clearPaths(moved.steps, [index - 1, index], slot) }
}

export function removePosition(draft: TacticDraft, index: number, slot: number): TacticDraft {
  const removed = updateStepAt(draft, index, (step) => ({
    ...step,
    positions: step.positions.filter((position) => position.slot !== slot),
  }))
  return { ...removed, steps: clearPaths(removed.steps, [index - 1], slot) }
}

export const updatePosition = (
  draft: TacticDraft,
  index: number,
  slot: number,
  changes: Partial<TacticStepPosition>,
): TacticDraft =>
  updateStepAt(draft, index, (step) => ({
    ...step,
    positions: step.positions.map((position) =>
      position.slot === slot ? { ...position, ...changes } : position,
    ),
  }))

const insertAfter = (steps: DraftStep[], index: number, step: DraftStep) => [
  ...steps.slice(0, index + 1),
  step,
  ...steps.slice(index + 1),
]

/** A new step after `index` with everyone where they were: usually only one or two players move. */
export function addStep(draft: TacticDraft, index: number): TacticDraft {
  const added: DraftStep = {
    key: crypto.randomUUID(),
    phase: 'Other',
    second: null,
    title: `Moment ${draft.steps.length + 1}`,
    description: null,
    bombX: null,
    bombY: null,
    positions: (draft.steps[index]?.positions ?? []).map(({ slot, x, y }) => ({
      slot,
      x,
      y,
      path: [],
      isRotation: false,
      note: null,
    })),
    throws: [],
    points: [],
  }
  return { ...draft, steps: insertAfter(clearPaths(draft.steps, [index]), index, added) }
}

/** The whole step once more, right after itself. */
export function copyStep(draft: TacticDraft, index: number): TacticDraft {
  const source = draft.steps[index]
  const copy: DraftStep = {
    ...source,
    key: crypto.randomUUID(),
    throws: source.throws.map((grenade) => ({ ...grenade, key: crypto.randomUUID() })),
    points: source.points.map((point) => ({ ...point, key: crypto.randomUUID() })),
  }
  return { ...draft, steps: insertAfter(clearPaths(draft.steps, [index]), index, copy) }
}

export function removeStep(draft: TacticDraft, index: number): TacticDraft {
  return { ...draft, steps: clearPaths(draft.steps, [index - 1]).filter((_, i) => i !== index) }
}

/** Swaps a step with its neighbour. */
export function moveStep(draft: TacticDraft, index: number, delta: -1 | 1): TacticDraft {
  const target = index + delta
  if (target < 0 || target >= draft.steps.length) return draft

  const first = Math.min(index, target)
  const steps = clearPaths(draft.steps, [first - 1, first, first + 1])
  ;[steps[index], steps[target]] = [steps[target], steps[index]]
  return { ...draft, steps }
}

export const hasContent = (step: DraftStep) =>
  step.positions.length > 0 || step.throws.length > 0 || step.points.length > 0 || Boolean(step.description)

export const throwCount = (draft: TacticDraft) =>
  draft.steps.reduce((sum, step) => sum + step.throws.length, 0)

export const canAddThrow = (draft: TacticDraft, index: number) =>
  draft.steps[index].throws.length < MAX_THROWS_PER_STEP && throwCount(draft) < MAX_THROWS

export const addThrow = (draft: TacticDraft, index: number, grenade: DraftThrow): TacticDraft =>
  updateStepAt(draft, index, (step) => ({ ...step, throws: [...step.throws, grenade] }))

export function newThrow(
  changes: Pick<TacticThrow, 'slot' | 'type' | 'landX' | 'landY'> & Partial<TacticThrow>,
): DraftThrow {
  return withKey({
    throwX: null,
    throwY: null,
    second: null,
    purpose: null,
    nadeEntryId: null,
    lineup: null,
    ...changes,
  })
}

/** Changes a throw. A lineup from a demo belongs to its exact spots and grenade, so moving either drops it. */
export function updateThrow(
  draft: TacticDraft,
  index: number,
  key: string,
  changes: Partial<TacticThrow>,
): TacticDraft {
  const breaksLineup = ['type', 'throwX', 'throwY', 'landX', 'landY'].some((field) => field in changes)

  return updateStepAt(draft, index, (step) => ({
    ...step,
    throws: step.throws.map((grenade) => {
      if (grenade.key !== key) return grenade
      return {
        ...grenade,
        ...changes,
        ...(breaksLineup ? { lineup: null } : {}),
        ...('type' in changes ? { nadeEntryId: null } : {}),
      }
    }),
  }))
}

export const removeThrow = (draft: TacticDraft, index: number, key: string): TacticDraft =>
  updateStepAt(draft, index, (step) => ({ ...step, throws: step.throws.filter((t) => t.key !== key) }))

export const pointCount = (draft: TacticDraft) =>
  draft.steps.reduce((sum, step) => sum + step.points.length, 0)

export const addPoint = (draft: TacticDraft, index: number, spot: RadarPoint): TacticDraft =>
  updateStepAt(draft, index, (step) => ({
    ...step,
    points: [...step.points, withKey({ ...spot, description: null, nadeEntryId: null })],
  }))

export const updatePoint = (
  draft: TacticDraft,
  index: number,
  key: string,
  changes: Partial<TacticPoint>,
): TacticDraft =>
  updateStepAt(draft, index, (step) => ({
    ...step,
    points: step.points.map((point) => (point.key === key ? { ...point, ...changes } : point)),
  }))

export const removePoint = (draft: TacticDraft, index: number, key: string): TacticDraft =>
  updateStepAt(draft, index, (step) => ({ ...step, points: step.points.filter((p) => p.key !== key) }))

/** Turns an old radar note with a linked lineup into a throw of its step; the lineup needs a landing spot. */
export function pointToThrow(draft: TacticDraft, index: number, key: string, nade: NadeEntry): TacticDraft {
  const point = draft.steps[index].points.find((candidate) => candidate.key === key)
  if (!point || nade.landingX === null || nade.landingY === null || !canAddThrow(draft, index)) return draft

  const player = draft.players.find(
    (candidate) =>
      (point.assignedUserId && candidate.assignedUserId === point.assignedUserId) ||
      (point.assignedRole && candidate.assignedRole === point.assignedRole),
  )
  const grenade = newThrow({
    slot: player?.slot ?? null,
    type: nade.type,
    throwX: nade.throwX ?? null,
    throwY: nade.throwY ?? null,
    landX: nade.landingX,
    landY: nade.landingY,
    purpose: point.description?.slice(0, MAX_PURPOSE_LENGTH) ?? null,
    nadeEntryId: nade.id,
  })
  return addThrow(removePoint(draft, index, key), index, grenade)
}
