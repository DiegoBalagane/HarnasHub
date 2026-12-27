import { describe, expect, it } from 'vitest'
import { vetoTemplate } from './templates'

describe('vetoTemplate', () => {
  it.each([
    ['BO1' as const, ['Ban', 'Ban', 'Ban', 'Ban', 'Ban', 'Ban', 'Decider']],
    ['BO3' as const, ['Ban', 'Ban', 'Pick', 'Pick', 'Ban', 'Ban', 'Decider']],
  ])('fills %s with every map once, sides taking turns', (format, actions) => {
    const steps = vetoTemplate(format)

    expect(steps.map((step) => step.action)).toEqual(actions)
    expect(new Set(steps.map((step) => step.mapName)).size).toBe(steps.length)
    expect(steps.slice(0, 2).map((step) => step.actor)).toEqual(['Us', 'Opponent'])
  })
})
