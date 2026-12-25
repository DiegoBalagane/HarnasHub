import { describe, expect, it } from 'vitest'
import { parseFaceitNickname } from './faceitNickname'

describe('parseFaceitNickname', () => {
  it('takes the nickname out of a profile link', () => {
    expect(parseFaceitNickname('https://www.faceit.com/pl/players/s1mple')).toBe('s1mple')
    expect(parseFaceitNickname(' faceit.com/en/players/Zo_-9/stats/cs2?x=1 ')).toBe('Zo_-9')
  })

  it('keeps a typed nickname, only trimmed', () => {
    expect(parseFaceitNickname('  s1mple ')).toBe('s1mple')
    expect(parseFaceitNickname('')).toBe('')
  })
})
