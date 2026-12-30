import { describe, expect, it } from 'vitest'
import type { TacticDetail } from '../../../../services/tacticsApi'
import {
  addStep,
  copyStep,
  draftProblem,
  moveStep,
  pointToThrow,
  setPosition,
  toDraft,
  toPayload,
  updateThrow,
} from './draft'

const tactic: TacticDetail = {
  id: 't1',
  mapName: 'Mirage',
  side: 'T',
  name: 'A',
  economy: 'FullBuy',
  note: null,
  createdByUserId: 'u1',
  mySlots: [],
  players: [{ slot: 1, label: 'Wejście', task: null, assignedUserId: null, assignedRole: 'AWPer' }],
  steps: [
    {
      phase: 'Setup',
      second: 0,
      title: 'Ustawienie',
      description: null,
      bombX: null,
      bombY: null,
      positions: [{ slot: 1, x: 0.1, y: 0.2, path: [0.3, 0.3], isRotation: false, note: 'n' }],
      throws: [
        {
          slot: 1,
          type: 'Smoke',
          throwX: 0.1,
          throwY: 0.2,
          landX: 0.5,
          landY: 0.5,
          second: 5,
          purpose: null,
          nadeEntryId: null,
          lineup: {
            x: 1,
            y: 2,
            z: 3,
            pitch: 0,
            yaw: 0,
            movement: 'Standing',
            crouched: false,
            approachX: null,
            approachY: null,
          },
        },
      ],
      points: [{ x: 0.4, y: 0.4, description: 'Dym', nadeEntryId: 'n1', assignedRole: 'AWPer' }],
    },
  ],
}

describe('tactic draft', () => {
  it('saves exactly what was read', () => {
    const { name, economy, note, players, steps } = tactic

    expect(toPayload(toDraft(tactic))).toEqual({ name, economy, note, players, steps })
  })

  it('adds a step with the positions only and copies a whole one', () => {
    const added = addStep(toDraft(tactic), 0).steps[1]
    expect(added.positions).toEqual([{ slot: 1, x: 0.1, y: 0.2, path: [], isRotation: false, note: null }])
    expect(added.throws).toEqual([])

    const copied = copyStep(toDraft(tactic), 0)
    expect(copied.steps[1].throws).toHaveLength(1)
    expect(copied.steps[1].throws[0].key).not.toBe(copied.steps[0].throws[0].key)
  })

  it('straightens the way to and from a moved player', () => {
    const two = addStep(toDraft(tactic), 0)
    const withPath = { ...two, steps: [toDraft(tactic).steps[0], two.steps[1]] }

    expect(setPosition(withPath, 1, 1, { x: 0.9, y: 0.9 }).steps[0].positions[0].path).toEqual([])
  })

  it('drops the demo lineup when a throw moves', () => {
    const draft = toDraft(tactic)
    const { key } = draft.steps[0].throws[0]

    expect(updateThrow(draft, 0, key, { purpose: 'x' }).steps[0].throws[0].lineup).not.toBeNull()
    expect(updateThrow(draft, 0, key, { landX: 0.6 }).steps[0].throws[0].lineup).toBeNull()
  })

  it('turns a note with a lineup into a throw of the matching player', () => {
    const draft = toDraft(tactic)
    const nade = { id: 'n1', type: 'Flash', landingX: 0.7, landingY: 0.8 } as never

    const step = pointToThrow(draft, 0, draft.steps[0].points[0].key, nade).steps[0]

    expect(step.points).toEqual([])
    expect(step.throws[1]).toMatchObject({ slot: 1, type: 'Flash', landX: 0.7, purpose: 'Dym' })
  })

  it('refuses times that go back', () => {
    const draft = addStep(toDraft(tactic), 0)
    draft.steps[1].second = 10

    expect(draftProblem(draft)).toBeNull()
    expect(draftProblem(moveStep(draft, 1, -1))).toBe('Moment 2 nie może być wcześniejszy niż poprzedni.')
  })
})
