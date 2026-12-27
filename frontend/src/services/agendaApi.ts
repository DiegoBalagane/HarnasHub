import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type AgendaItemKind = 'Text' | 'Tactic' | 'Nade' | 'Round'

/** One point of a training agenda. */
export interface AgendaItem {
  id: string
  kind: AgendaItemKind
  title: string
  targetId: string | null
  roundNumber: number | null
  isDone: boolean
}

export type AgendaItemInput = Omit<AgendaItem, 'id'>

export const agendaApi = {
  getAgenda: (eventId: string) => apiClient.get<AgendaItem[]>(API_ENDPOINTS.agenda(eventId)),
  /** Replaces the whole agenda; list order is display order. */
  setAgenda: (eventId: string, items: AgendaItemInput[]) =>
    apiClient.put<AgendaItem[]>(API_ENDPOINTS.agenda(eventId), { items }),
  setDone: (eventId: string, itemId: string, isDone: boolean) =>
    apiClient.put<void>(API_ENDPOINTS.agendaItemDone(eventId, itemId), { isDone }),
}
