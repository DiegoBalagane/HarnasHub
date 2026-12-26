import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'
import { DEMO_DIRECT_UPLOAD_MAX_BYTES } from '../../../constants'
import { jobsApi, type JobAccepted } from '../../../services/jobsApi'
import {
  resultsApi,
  type AddResultPayload,
  type AnalyzeDemoResult,
  type UpdateResultPayload,
} from '../../../services/resultsApi'
import { uploadWithProgress } from '../../../services/opponentDemosApi'
import { useBackgroundJob } from '../../jobs/hooks/useBackgroundJob'
import { useJobStore } from '../../jobs/stores/useJobStore'

/** Fetches every logged result, most recent first. */
export function useResults() {
  return useQuery({
    queryKey: ['results'],
    queryFn: resultsApi.getResults,
  })
}

/** Logs a new result and refreshes the results list. */
export function useAddResult() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: AddResultPayload) => resultsApi.addResult(payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['results'] })
    },
  })
}

/** Uploads a demo and starts its background analysis. Demos over DEMO_DIRECT_UPLOAD_MAX_BYTES go through object storage
 * instead of this app's own server, since the hosting platform's edge proxy rejects large request bodies well before our
 * own (much higher) server-side limit. The original file name travels along for FACEIT match recognition. */
async function startDemoAnalysis(
  demoFile: File,
  onUploadProgress: (fraction: number) => void,
  signal: AbortSignal,
): Promise<JobAccepted> {
  if (demoFile.size <= DEMO_DIRECT_UPLOAD_MAX_BYTES) {
    return resultsApi.analyzeDemo(demoFile, onUploadProgress, signal)
  }

  const { uploadUrl, objectKey } = await resultsApi.presignDemoUpload(demoFile.size)
  await uploadWithProgress(uploadUrl, demoFile, onUploadProgress, signal)
  const accepted = await resultsApi.analyzeDemoFromStorage(objectKey, demoFile.name)
  // Cancelled while the job was being started: the form must not pick it up again.
  signal.throwIfAborted()
  return accepted
}

/** Lives outside the form, so an upload left running by a closed modal can still be cancelled after reopening. */
let demoUpload: AbortController | null = null
/** The demo last picked, kept for "Spróbuj ponownie" (a File cannot be stored, so a refresh forgets it). */
let lastDemo: File | null = null

/** Slot of the add-result demo analysis: keeps the job alive when the modal is closed and restores it on reopening. */
export const ANALYZE_DEMO_SLOT = 'add-result-demo'

/** Parses an uploaded demo (as a background job) into a map/score/team-split preview exposed as `result` —
 * nothing is saved until addResult is submitted. The job id lives in a session slot, so it survives closing the form. */
export function useAnalyzeDemo() {
  const job = useBackgroundJob<File, AnalyzeDemoResult>(
    (demoFile, onUploadProgress) => {
      demoUpload = new AbortController()
      lastDemo = demoFile
      return startDemoAnalysis(demoFile, onUploadProgress, demoUpload.signal)
    },
    { slot: ANALYZE_DEMO_SLOT },
  )
  const { reset, start } = job
  /** Stops the upload, or the analysis running on the server. */
  const cancel = useCallback(() => {
    const jobId = useJobStore.getState().jobsBySlot[ANALYZE_DEMO_SLOT]
    // Best effort: a job that has just finished or is gone needs no stopping.
    if (jobId) void jobsApi.cancelJob(jobId).catch(() => undefined)
    // Reset first: it detaches the mutation, so the abort is not shown as an error.
    reset()
    demoUpload?.abort()
  }, [reset])

  const retry = useCallback(() => {
    if (lastDemo) start(lastDemo)
  }, [start])

  return { ...job, cancel, retry: job.error && lastDemo ? retry : undefined }
}

/** Edits a logged result's metadata and refreshes the results list. */
export function useUpdateResult() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ matchResultId, payload }: { matchResultId: string; payload: UpdateResultPayload }) =>
      resultsApi.updateResult(matchResultId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['results'] })
    },
  })
}

/** Deletes a logged result (and its stat lines) and refreshes the results list. */
export function useDeleteResult() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (matchResultId: string) => resultsApi.deleteResult(matchResultId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['results'] })
    },
  })
}
