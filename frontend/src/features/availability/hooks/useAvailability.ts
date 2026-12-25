import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  availabilityApi,
  type CreateVacationPayload,
  type SetDayAvailabilityPayload,
} from '../../../services/availabilityApi'
import { useOptimisticMutation } from '../../../services/optimistic'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { dayPatches } from '../dayPatches'

/** Fetches the whole team's effective availability for the week starting at the given yyyy-MM-dd Monday. */
export function useWeekAvailability(weekStartIso: string) {
  return useQuery({
    queryKey: ['availability', 'week', weekStartIso],
    queryFn: () => availabilityApi.getWeek(weekStartIso),
  })
}

/** Declares the current user's availability for one day: visible at once, rolled back if saving fails. */
export function useSetDayAvailability() {
  return useOptimisticMutation<SetDayAvailabilityPayload>({
    name: 'availability-day',
    mutationFn: (payload) => availabilityApi.setDay(payload),
    itemId: (payload) => payload.date,
    patches: (payload) => dayPatches(payload, useAuthStore.getState().userId),
    invalidate: [['availability'], ['dashboard'], ['calendar']],
    errorMessage: 'Nie udało się zapisać dostępności. Przywrócono poprzednią.',
  })
}

/** Fetches the current user's own time-off ranges. */
export function useVacations() {
  return useQuery({
    queryKey: ['availability', 'vacations'],
    queryFn: availabilityApi.getVacations,
  })
}

/** Adds a time-off range for the current user and refreshes availability and dashboard data. */
export function useSetVacation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: CreateVacationPayload) => availabilityApi.createVacation(payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['availability'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}

/** Edits an existing time-off range in place and refreshes availability and dashboard data. */
export function useUpdateVacation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ vacationId, payload }: { vacationId: string; payload: CreateVacationPayload }) =>
      availabilityApi.updateVacation(vacationId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['availability'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
    },
  })
}
