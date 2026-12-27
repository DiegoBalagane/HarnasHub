import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export type ReadReceiptKind = 'GamePlan' | 'Tactic'

/** Who of the squad has confirmed reading one plan or tactic. */
export interface ReadReceipts {
  isReadByMe: boolean
  read: string[]
  unread: string[]
}

export const readReceiptsApi = {
  getReceipts: (kind: ReadReceiptKind, targetId: string) =>
    apiClient.get<ReadReceipts>(API_ENDPOINTS.readReceipt(kind, targetId)),
  acknowledge: (kind: ReadReceiptKind, targetId: string) =>
    apiClient.put<void>(API_ENDPOINTS.readReceipt(kind, targetId), {}),
}
