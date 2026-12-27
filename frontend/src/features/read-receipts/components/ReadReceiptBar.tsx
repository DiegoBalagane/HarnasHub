import { Button } from '../../../components/ui/Button'
import { SectionError } from '../../../components/ui/SectionStates'
import type { ReadReceiptKind } from '../../../services/readReceiptsApi'
import { useAcknowledgeRead, useReadReceipts } from '../hooks/useReadReceipts'

/** "I have read it" button plus the list of squad members who have not confirmed yet. */
export function ReadReceiptBar({ kind, targetId }: { kind: ReadReceiptKind; targetId: string }) {
  const { data } = useReadReceipts(kind, targetId)
  const acknowledge = useAcknowledgeRead(kind, targetId)

  if (!data) return null

  const total = data.read.length + data.unread.length

  return (
    <div className="flex flex-col gap-1">
      <div className="flex flex-wrap items-center gap-3">
        {data.isReadByMe ? (
          <span className="text-sm text-success-300">✓ Przeczytane</span>
        ) : (
          <Button
            variant="secondary"
            type="button"
            onClick={() => acknowledge.mutate()}
            disabled={acknowledge.isPending}
          >
            Przeczytałem
          </Button>
        )}
        {total > 0 && (
          <span className="min-w-0 text-xs break-words text-text-subtle">
            Potwierdziło {data.read.length} z {total}
            {data.unread.length > 0 && ` · brakuje: ${data.unread.join(', ')}`}
          </span>
        )}
      </div>
      {acknowledge.isError && <SectionError message="Nie udało się potwierdzić." compact />}
    </div>
  )
}
