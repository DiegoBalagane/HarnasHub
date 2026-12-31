import { describe, expect, it } from 'vitest'
import type { MyTacticTask } from '../../services/tacticsApi'
import { groupByEconomy, myNades } from './myMapTasks'

const task = (tacticId: string, changes: Partial<MyTacticTask> = {}): MyTacticTask => ({
  tacticId,
  tacticName: tacticId,
  mapName: 'Mirage',
  side: 'T',
  playerLabel: 'Wejście',
  stepNumber: null,
  stepTitle: null,
  second: null,
  kind: 'Player',
  description: null,
  nadeTitle: null,
  economy: 'FullBuy',
  nadeEntryId: null,
  ...changes,
})

describe('groupByEconomy', () => {
  it('orders the groups by economy and keeps one line per tactic of the side', () => {
    const groups = groupByEconomy(
      [
        task('full', { description: 'Wchodzisz pierwszy.' }),
        task('full', { kind: 'Throw', description: 'Flash' }),
        task('pistol', { economy: 'Pistol', kind: 'Point', playerLabel: null, description: 'Uważaj' }),
        task('ct', { side: 'CT' }),
      ],
      'T',
    )

    expect(groups.map((group) => group.economy)).toEqual(['Pistol', 'FullBuy'])
    expect(groups[0].rows).toEqual([
      { tacticId: 'pistol', tacticName: 'pistol', playerLabel: null, description: 'Uważaj' },
    ])
    expect(groups[1].rows).toEqual([
      { tacticId: 'full', tacticName: 'full', playerLabel: 'Wejście', description: 'Wchodzisz pierwszy.' },
    ])
  })
})

describe('myNades', () => {
  it('lists a grenade of two tactics once and skips throws without a library entry', () => {
    const nades = myNades(
      [
        task('a', { kind: 'Throw', nadeEntryId: 'n1', nadeTitle: 'Smoke CT' }),
        task('b', { kind: 'Throw', nadeEntryId: 'n1', nadeTitle: 'Smoke CT' }),
        task('b', { kind: 'Throw' }),
        task('c', { side: 'CT', nadeEntryId: 'n2', nadeTitle: 'Molotov' }),
      ],
      'T',
    )

    expect(nades).toEqual([{ id: 'n1', title: 'Smoke CT' }])
  })
})
