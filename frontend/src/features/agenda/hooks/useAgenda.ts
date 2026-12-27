import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { agendaApi, type AgendaItemInput } from '../../../services/agendaApi'

const agendaKey = (eventId: string) => ['agenda', eventId]

/** The training agenda of one event. */
export function useAgenda(eventId: string) {
  return useQuery({ queryKey: agendaKey(eventId), queryFn: () => agendaApi.getAgenda(eventId) })
}

/** Replaces an event's agenda (Coach/Manager). */
export function useSetAgenda(eventId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (items: AgendaItemInput[]) => agendaApi.setAgenda(eventId, items),
    onSuccess: (items) => queryClient.setQueryData(agendaKey(eventId), items),
  })
}

/** Ticks or unticks one point (Coach/Manager). */
export function useSetAgendaItemDone(eventId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ itemId, isDone }: { itemId: string; isDone: boolean }) =>
      agendaApi.setDone(eventId, itemId, isDone),
    onSettled: () => queryClient.invalidateQueries({ queryKey: agendaKey(eventId) }),
  })
}
