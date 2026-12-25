import { describe, expect, it } from 'vitest'
import { isValidSteamId64, readSteamIdInput } from './steamId'

describe('isValidSteamId64', () => {
  it('accepts an empty value and a well-formed id', () => {
    expect(isValidSteamId64('')).toBe(true)
    expect(isValidSteamId64('  ')).toBe(true)
    expect(isValidSteamId64('76561198012345678')).toBe(true)
  })

  it('accepts exactly the range of personal accounts', () => {
    expect(isValidSteamId64('76561197960265728')).toBe(true)
    expect(isValidSteamId64('76561202255233023')).toBe(true)
    expect(isValidSteamId64('76561197960265727')).toBe(false)
    expect(isValidSteamId64('76561202255233024')).toBe(false)
  })

  it('rejects wrong length, prefix and non-digits', () => {
    expect(isValidSteamId64('7656119801234567')).toBe(false)
    expect(isValidSteamId64('765611980123456789')).toBe(false)
    expect(isValidSteamId64('12345678901234567')).toBe(false)
    expect(isValidSteamId64('7656119801234567a')).toBe(false)
  })
})

describe('readSteamIdInput', () => {
  it('takes the number out of a profiles link and leaves a plain number alone', () => {
    expect(readSteamIdInput('https://steamcommunity.com/profiles/76561198012345678/').value).toBe(
      '76561198012345678',
    )
    expect(readSteamIdInput('76561198012345678')).toEqual({ value: '76561198012345678', isVanityLink: false })
  })

  it('recognises a custom-URL link, which has no number', () => {
    expect(readSteamIdInput('steamcommunity.com/id/zenek').isVanityLink).toBe(true)
  })
})
