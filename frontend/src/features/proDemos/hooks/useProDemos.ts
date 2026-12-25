import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect } from 'react'
import { PRO_DEMO_UPLOAD } from '../../../constants'
import { proDemosApi } from '../../../services/proDemosApi'
import { isPending, useProUploadStore } from '../stores/useProUploadStore'

/** Refetches the pro demos, their values and the model's counts. */
export function useInvalidateProDemos() {
  const queryClient = useQueryClient()
  return useCallback(() => {
    void queryClient.invalidateQueries({ queryKey: ['pro-demos'] })
    void queryClient.invalidateQueries({ queryKey: ['round-model'] })
  }, [queryClient])
}

/** Refetches the pro demos and the model's counts whenever an upload of this tab finishes. */
export function useRefreshAfterUploads() {
  const invalidate = useInvalidateProDemos()
  const finished = useProUploadStore((state) => state.items.filter((item) => !isPending(item)).length)

  useEffect(() => {
    if (finished > 0) invalidate()
  }, [finished, invalidate])
}

/** Stored pro demos and uploads in progress; polls while the server is still working. */
export function useProDemos() {
  return useQuery({
    queryKey: ['pro-demos', 'list'],
    queryFn: proDemosApi.getDemos,
    refetchInterval: (query) =>
      query.state.data?.jobs.some((job) => job.status === 'Queued' || job.status === 'Running')
        ? PRO_DEMO_UPLOAD.listPollIntervalMs
        : false,
  })
}

/** Reference values; refetched when the list of demos changes, with the old ones shown meanwhile. */
export function useProBenchmarks(demoCount: number) {
  return useQuery({
    queryKey: ['pro-demos', 'benchmarks', demoCount],
    queryFn: proDemosApi.getBenchmarks,
    placeholderData: keepPreviousData,
  })
}

/** Corrects a demo's match date and source. */
export function useUpdateDemo() {
  const invalidate = useInvalidateProDemos()
  return useMutation({
    mutationFn: ({ id, playedAtUtc, source }: { id: string; playedAtUtc: string; source: string }) =>
      proDemosApi.updateDemo(id, playedAtUtc, source),
    onSuccess: invalidate,
  })
}

/** Removes a demo. */
export function useDeleteDemo() {
  const invalidate = useInvalidateProDemos()
  return useMutation({ mutationFn: proDemosApi.deleteDemo, onSuccess: invalidate })
}

/** Removes a failed or duplicate upload from the list. */
export function useDismissJob() {
  const invalidate = useInvalidateProDemos()
  return useMutation({ mutationFn: proDemosApi.dismissJob, onSettled: invalidate })
}

/** Uploads a role file, or with `null` removes all roles. */
export function useSaveRoles() {
  const invalidate = useInvalidateProDemos()
  return useMutation({
    mutationFn: async (file: File | null) => {
      if (file) return proDemosApi.setRoles(await file.text())
      await proDemosApi.deleteRoles()
      return null
    },
    onSuccess: invalidate,
  })
}
