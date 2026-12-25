import { describe, expect, it } from 'vitest'
import { parseSteamCallback } from './steamCallback'

describe('parseSteamCallback', () => {
  it('keeps the signature characters and only the openid fields', () => {
    const hash = `#state=abc&extra=1&openid.mode=id_res&openid.sig=${encodeURIComponent('a+b/c=')}`

    expect(parseSteamCallback(hash)).toEqual({
      kind: 'response',
      state: 'abc',
      parameters: { 'openid.mode': 'id_res', 'openid.sig': 'a+b/c=' },
    })
  })

  it('tells a cancelled sign-in from an unusable one', () => {
    expect(parseSteamCallback('#openid.mode=cancel').kind).toBe('cancelled')
    expect(parseSteamCallback('#error=invalid').kind).toBe('invalid')
    expect(parseSteamCallback('').kind).toBe('invalid')
  })
})
