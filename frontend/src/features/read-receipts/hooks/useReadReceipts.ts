import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { readReceiptsApi, type ReadReceiptKind } from '../../../services/readReceiptsApi'

const receiptsKey = (kind: ReadReceiptKind, targetId: string) => ['read-receipts', kind, targetId]

/** Read confirmations of one plan or tactic. */
export function useReadReceipts(kind: ReadReceiptKind, targetId: string) {
  return useQuery({
    queryKey: receiptsKey(kind, targetId),
    queryFn: () => readReceiptsApi.getReceipts(kind, targetId),
  })
}

/** Confirms that the signed-in member has read it. */
export function useAcknowledgeRead(kind: ReadReceiptKind, targetId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => readReceiptsApi.acknowledge(kind, targetId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: receiptsKey(kind, targetId) }),
  })
}
