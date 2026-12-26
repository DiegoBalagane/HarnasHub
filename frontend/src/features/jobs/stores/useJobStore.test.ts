import { beforeEach, describe, expect, it } from 'vitest'
import { STORAGE_KEYS } from '../../../constants'
import { useJobStore } from './useJobStore'

describe('useJobStore', () => {
  beforeEach(() => {
    useJobStore.setState({ jobsBySlot: {}, handledJobIds: {} })
    sessionStorage.clear()
  })

  it('finds the job of a slot again after a refresh', async () => {
    useJobStore.getState().setSlotJob('add-result-demo', 'job-1')
    const stored = sessionStorage.getItem(STORAGE_KEYS.jobSlots) as string

    // What a reload does: empty memory, then the stored value read back.
    useJobStore.setState({ jobsBySlot: {} })
    sessionStorage.setItem(STORAGE_KEYS.jobSlots, stored)
    await useJobStore.persist.rehydrate()

    expect(useJobStore.getState().jobsBySlot['add-result-demo']).toBe('job-1')
  })
})
