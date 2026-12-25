import { describe, expect, it } from 'vitest'
import { opponentTabFrom } from './opponentTabs'

describe('opponentTabFrom', () => {
  it('takes a known tab and falls back to the route default', () => {
    expect(opponentTabFrom('maps', 'profile')).toBe('maps')
    expect(opponentTabFrom('nope', 'summary')).toBe('summary')
    expect(opponentTabFrom(null, 'profile')).toBe('profile')
  })
})
