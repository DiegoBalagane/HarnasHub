import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'
import { modelApi } from '../../../services/modelApi'

const demosKey = ['round-model', 'demos']
const versionsKey = ['round-model', 'versions']

/** Refetches the demo list and the versions. */
export function useInvalidateModel() {
  const queryClient = useQueryClient()
  return useCallback(() => {
    void queryClient.invalidateQueries({ queryKey: ['round-model'] })
  }, [queryClient])
}

/** Uploaded pro demos with the counts training depends on. */
export function useTrainingDemos() {
  return useQuery({ queryKey: demosKey, queryFn: modelApi.getDemos })
}

/** Trained versions and the training in progress. */
export function useModelVersions() {
  return useQuery({ queryKey: versionsKey, queryFn: modelApi.getVersions })
}

/** Corrects a demo's match date and source. */
export function useUpdateDemo() {
  const invalidate = useInvalidateModel()
  return useMutation({
    mutationFn: ({ id, playedAtUtc, source }: { id: string; playedAtUtc: string; source: string }) =>
      modelApi.updateDemo(id, playedAtUtc, source),
    onSuccess: invalidate,
  })
}

/** Removes a demo. */
export function useDeleteDemo() {
  const invalidate = useInvalidateModel()
  return useMutation({ mutationFn: modelApi.deleteDemo, onSuccess: invalidate })
}

/** Switches a version on, or with `null` switches the model off. */
export function useSwitchVersion() {
  const invalidate = useInvalidateModel()
  return useMutation({
    mutationFn: (id: string | null) => (id === null ? modelApi.deactivate() : modelApi.activate(id)),
    onSettled: invalidate,
  })
}

/** Stops the training in progress. */
export function useCancelTraining() {
  const invalidate = useInvalidateModel()
  return useMutation({ mutationFn: modelApi.cancelTraining, onSuccess: invalidate })
}
