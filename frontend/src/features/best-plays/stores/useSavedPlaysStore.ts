import { create } from 'zustand'
import { createJSONStorage, persist } from 'zustand/middleware'
import { STORAGE_KEYS } from '../../../constants'

interface SavedPlaysState {
  /** Id of the created Playbook entry per generated result, keyed `jobId:kind:resultId`. */
  saved: Record<string, string>
  markSaved: (key: string, entryId: string) => void
}

/** Remembers what was already saved from a generated result, so a reload or tab switch can't save it twice. */
export const useSavedPlaysStore = create<SavedPlaysState>()(
  persist(
    (set) => ({
      saved: {},
      markSaved: (key, entryId) => set((state) => ({ saved: { ...state.saved, [key]: entryId } })),
    }),
    { name: STORAGE_KEYS.savedPlays, storage: createJSONStorage(() => sessionStorage) },
  ),
)
