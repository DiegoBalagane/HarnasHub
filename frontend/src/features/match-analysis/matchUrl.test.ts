import { describe, expect, it } from 'vitest'
import { viewFromParams, viewToParams } from './matchUrl'

describe('match page URL', () => {
  it('opens the linked round on the rounds tab', () => {
    expect(viewFromParams(new URLSearchParams('round=14'))).toEqual({ tab: 'rounds', round: 14, player: '' })
    expect(viewFromParams(new URLSearchParams('tab=rounds&round=14')).round).toBe(14)
  })

  it('falls back to the overview for unknown or broken values', () => {
    expect(viewFromParams(new URLSearchParams('tab=nope&round=x'))).toEqual({
      tab: 'overview',
      round: null,
      player: '',
    })
  })

  it('keeps only what the tab needs', () => {
    expect(viewToParams({ tab: 'players', round: 3, player: 'p1' }).toString()).toBe('tab=players&player=p1')
    expect(viewToParams({ tab: 'overview', round: 3, player: 'p1' }).toString()).toBe('')
  })
})
