import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'
import { useSearchParams } from 'react-router-dom'
import { bestPlaysApi, type BestPlays } from '../../../services/bestPlaysApi'
import { nadesApi, type AddNadePayload } from '../../../services/nadesApi'
import { tacticsApi, type CreateTacticPayload } from '../../../services/tacticsApi'
import { useJob } from '../../jobs/hooks/useJob'
import { useSavedPlaysStore } from '../stores/useSavedPlaysStore'

/** Starts a generation and follows it; the job id lives in the `job` query parameter so a reload keeps the result. */
export function useBestPlays() {
  const [searchParams, setSearchParams] = useSearchParams()
  const jobId = searchParams.get('job')
  const tracked = useJob<BestPlays>(jobId)

  const generate = useMutation({
    mutationFn: bestPlaysApi.generate,
    onSuccess: ({ jobId: nextId }) =>
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)
          next.set('job', nextId)
          // A new result starts from its first item.
          next.delete('view')
          next.delete('item')
          return next
        },
        { replace: true },
      ),
  })

  const { mutate } = generate
  const start = useCallback(
    (payload: Parameters<typeof bestPlaysApi.generate>[0]) => mutate(payload),
    [mutate],
  )

  return {
    jobId,
    start,
    job: tracked.job,
    result: tracked.result,
    isStarting: generate.isPending,
    isBusy: generate.isPending || tracked.isActive,
    isExpired: tracked.isMissing,
    error: generate.error?.message ?? (tracked.isMissing ? null : tracked.error),
  }
}

/** Saves one generated grenade to the library and remembers it under `savedKey`. */
export function useSaveBestNade(savedKey: string) {
  const queryClient = useQueryClient()
  const markSaved = useSavedPlaysStore((state) => state.markSaved)

  return useMutation({
    mutationFn: (payload: AddNadePayload) => nadesApi.addNade(payload),
    onSuccess: (nade) => {
      markSaved(savedKey, nade.id)
      return queryClient.invalidateQueries({ queryKey: ['nades'] })
    },
  })
}

/** Saves one generated tactic with all its steps and remembers it under `savedKey`. */
export function useSaveBestTactic(savedKey: string) {
  const queryClient = useQueryClient()
  const markSaved = useSavedPlaysStore((state) => state.markSaved)

  return useMutation({
    mutationFn: (payload: CreateTacticPayload) => tacticsApi.createTactic(payload),
    onSuccess: (tactic) => {
      markSaved(savedKey, tactic.id)
      queryClient.invalidateQueries({ queryKey: ['tactics'] })
      queryClient.invalidateQueries({ queryKey: ['nades'] })
    },
  })
}
