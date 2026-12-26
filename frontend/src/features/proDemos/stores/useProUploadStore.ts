import { create } from 'zustand'
import { PRO_DEMO_UPLOAD } from '../../../constants'
import { ApiError } from '../../../services/apiClient'
import { isJobFinished, jobsApi, type Job } from '../../../services/jobsApi'
import type { TrainingDemoAnalysis } from '../../../services/modelApi'
import { proDemosApi } from '../../../services/proDemosApi'
import { uploadWithProgress } from '../../../services/opponentDemosApi'
import { resultsApi } from '../../../services/resultsApi'
import { holdUnload } from '../../../services/unloadGuard'

export type UploadStatus = 'queued' | 'uploading' | 'analysing' | 'done' | 'duplicate' | 'error'

/** One file of the pro demo queue; `progress` is 0–1 of the current stage. */
export interface ProUploadItem {
  id: string
  file: File
  playedAtUtc: string
  source: string
  status: UploadStatus
  progress: number
  message?: string
}

interface ProUploadState {
  items: ProUploadItem[]
  /** Adds files with the date and source of their batch and starts as many as the limits allow. */
  enqueue: (files: File[], playedAtUtc: string, source: string) => void
  /** Sends a failed file again. */
  retry: (id: string) => void
  /** Drops finished rows. */
  clearFinished: () => void
}

const finished: UploadStatus[] = ['done', 'duplicate', 'error']

/** Whether a file is still on its way. */
export const isPending = (item: ProUploadItem) => !finished.includes(item.status)

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

/** Held while files are queued: they would have to be sent again after a reload or a closed tab. */
let releaseUnload: (() => void) | null = null

/** The queue lives outside React, so it keeps going while the manager looks at other pages. */
export const useProUploadStore = create<ProUploadState>((set, get) => {
  const update = (id: string, patch: Partial<ProUploadItem>) =>
    set((state) => ({
      items: state.items.map((item) => (item.id === id ? { ...item, ...patch } : item)),
    }))

  /** Repeats a request the server refused only because of its limits (429, or too many jobs at once). */
  async function whenAllowed<T>(id: string, request: () => Promise<T>): Promise<T> {
    for (let attempt = 0; ; attempt++) {
      try {
        const result = await request()
        if (attempt > 0) update(id, { message: undefined })
        return result
      } catch (error) {
        const limited = error instanceof ApiError && (error.status === 429 || error.status === 409)
        if (!limited || attempt >= PRO_DEMO_UPLOAD.maxRetries) throw error
        update(id, { message: 'Limit serwera — spróbuję ponownie za chwilę.' })
        await wait(PRO_DEMO_UPLOAD.retryDelayMs)
      }
    }
  }

  async function follow(id: string, jobId: string): Promise<Job<TrainingDemoAnalysis>> {
    let failures = 0
    for (;;) {
      await wait(PRO_DEMO_UPLOAD.pollIntervalMs)
      try {
        const job = await jobsApi.getJob<TrainingDemoAnalysis>(jobId)
        failures = 0
        if (isJobFinished(job)) return job
        update(id, { progress: job.progress / 100 })
      } catch (error) {
        if (++failures >= PRO_DEMO_UPLOAD.maxPollFailures) throw error
      }
    }
  }

  async function run({ id, file, playedAtUtc, source }: ProUploadItem) {
    try {
      const { uploadUrl, objectKey } = await whenAllowed(id, () => resultsApi.presignDemoUpload(file.size))
      await uploadWithProgress(uploadUrl, file, (progress) => update(id, { progress }))
      const { jobId } = await whenAllowed(id, () =>
        proDemosApi.analyzeDemo(
          objectKey,
          playedAtUtc,
          source,
          file.name.slice(0, PRO_DEMO_UPLOAD.maxFileNameLength),
        ),
      )
      update(id, { status: 'analysing', progress: 0 })
      pump()

      const job = await follow(id, jobId)
      if (job.status === 'Failed') {
        update(id, { status: 'error', message: job.error ?? 'Błąd analizy demki.' })
      } else if (job.result?.duplicateReason) {
        update(id, { status: 'duplicate', message: job.result.duplicateReason })
      } else {
        update(id, { status: 'done', message: undefined })
      }
    } catch (error) {
      update(id, {
        status: 'error',
        message: error instanceof Error ? error.message : 'Błąd wgrywania demki.',
      })
    }
    pump()
  }

  /** Starts queued files while both limits allow. */
  function pump() {
    for (;;) {
      const { items } = get()
      const uploading = items.filter((item) => item.status === 'uploading').length
      const active = uploading + items.filter((item) => item.status === 'analysing').length
      const next = items.find((item) => item.status === 'queued')
      if (
        !next ||
        uploading >= PRO_DEMO_UPLOAD.concurrentUploads ||
        active >= PRO_DEMO_UPLOAD.maxActiveFiles
      ) {
        break
      }
      update(next.id, { status: 'uploading' })
      void run(next)
    }

    if (get().items.some(isPending)) releaseUnload ??= holdUnload()
    else {
      releaseUnload?.()
      releaseUnload = null
    }
  }

  return {
    items: [],
    enqueue: (files, playedAtUtc, source) => {
      const added = files.map((file) => ({
        id: crypto.randomUUID(),
        file,
        playedAtUtc,
        source,
        status: 'queued' as const,
        progress: 0,
      }))
      set((state) => ({ items: [...state.items, ...added] }))
      pump()
    },
    retry: (id) => {
      update(id, { status: 'queued', progress: 0, message: undefined })
      pump()
    },
    clearFinished: () => set((state) => ({ items: state.items.filter(isPending) })),
  }
})
