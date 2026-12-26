import { describe, expect, it } from 'vitest'
import { holdUnload } from './unloadGuard'

function leaveIsBlocked() {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)
  return event.defaultPrevented
}

describe('holdUnload', () => {
  it('asks before leaving until every hold is released', () => {
    const first = holdUnload()
    const second = holdUnload()
    first()
    first()
    expect(leaveIsBlocked()).toBe(true)

    second()
    expect(leaveIsBlocked()).toBe(false)
  })
})
