import { create } from 'zustand'

interface ListLimitState {
  /** Size at which the last shown list was cut off, or null when nothing was cut. */
  limit: number | null
  report: (limit: number) => void
  dismiss: () => void
}

/** Remembers that the server returned a list at its hard maximum, so the user can be told some items may be missing. */
export const useListLimitStore = create<ListLimitState>((set) => ({
  limit: null,
  report: (limit) => set({ limit }),
  dismiss: () => set({ limit: null }),
}))
