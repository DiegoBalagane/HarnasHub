import { describe, expect, it } from 'vitest'
import { isFaceitRoomUrl } from './faceitRoom'

describe('isFaceitRoomUrl', () => {
  it('accepts only FACEIT match rooms', () => {
    expect(isFaceitRoomUrl('https://www.faceit.com/pl/cs2/room/1-abc')).toBe(true)
    expect(isFaceitRoomUrl('https://www.faceit.com/pl/teams/abc')).toBe(false)
    expect(isFaceitRoomUrl('https://evil.example/faceit.com/room/1')).toBe(false)
    expect(isFaceitRoomUrl(null)).toBe(false)
  })
})
