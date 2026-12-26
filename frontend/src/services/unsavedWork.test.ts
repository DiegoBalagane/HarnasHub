import { describe, expect, it, vi } from 'vitest'
import { holdUnload } from './unloadGuard'
import { claimUnsaved, hasUnsavedWork, subscribeUnsavedWork } from './unsavedWork'

describe('unsavedWork', () => {
  it('lasts until every claim and hold is released, and tells subscribers', () => {
    const listener = vi.fn()
    const unsubscribe = subscribeUnsavedWork(listener)
    expect(hasUnsavedWork()).toBe(false)

    const releaseForm = claimUnsaved()
    const releaseUpload = holdUnload()
    releaseForm()
    releaseForm()
    expect(hasUnsavedWork()).toBe(true)

    releaseUpload()
    expect(hasUnsavedWork()).toBe(false)
    expect(listener).toHaveBeenCalledTimes(4)
    unsubscribe()
  })
})
