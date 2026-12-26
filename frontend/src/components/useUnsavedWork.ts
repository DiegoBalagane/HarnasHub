import { useEffect } from 'react'
import { claimUnsaved } from '../services/unsavedWork'

/** Reports that a form holds changes not saved yet, so an app update waits for them. */
export function useUnsavedWork(isDirty: boolean) {
  useEffect(() => (isDirty ? claimUnsaved() : undefined), [isDirty])
}
