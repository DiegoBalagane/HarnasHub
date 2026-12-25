import { memo, useCallback, useState } from 'react'
import type { KeyMomentsStatus } from '../../../services/keyMomentsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useKeyMoments } from '../hooks/useKeyMoments'
import { KeyMomentsList } from './KeyMomentsList'
import { KeyMomentsReviewForm } from './KeyMomentsReviewForm'
import { LoadError } from './LoadError'
import { RoundReplayModal } from './RoundReplayModal'

const explanations: Partial<Record<KeyMomentsStatus, string>> = {
  TeamUnknown: 'Nie rozpoznano naszej drużyny — poproś graczy o połączenie konta Steam w ustawieniach.',
  NoPositions: 'Ta demka została przeanalizowana bez pozycji graczy — podmień ją w zakładce „Rundy”.',
  NoUsableRounds: 'Żadna runda nie nadaje się do oceny (potrzebne 5 na 5 z kompletem danych).',
}

/**
 * The model's key moments of a match. Anyone but a coach or manager sees nothing at all — no loading, no error —
 * unless something was shared with the team.
 */
export const KeyMomentsPanel = memo(function KeyMomentsPanel({ matchResultId }: { matchResultId: string }) {
  const canManage = useIsCoachOrManager()
  const { query, approve, revoke } = useKeyMoments(matchResultId)
  const [replayRound, setReplayRound] = useState<number | null>(null)
  const { mutate: approveMutate, reset: resetApprove } = approve
  const { mutate: revokeMutate, reset: resetRevoke } = revoke
  const onApprove = useCallback(
    (fingerprint: string, momentIds: string[]) => {
      resetRevoke()
      approveMutate({ fingerprint, momentIds })
    },
    [approveMutate, resetRevoke],
  )
  const onRevoke = useCallback(() => {
    resetApprove()
    revokeMutate()
  }, [revokeMutate, resetApprove])

  const data = query.data
  const explanation = data && explanations[data.status]
  const content = data?.status === 'Ready' ? data.content : null
  const failed = canManage && query.error
  const actionError = approve.error ?? revoke.error

  // Nothing while loading either: with the feature off the section must not flash.
  if (!content && !(canManage && (explanation || failed))) {
    return null
  }

  return (
    <section className="flex min-w-0 flex-col gap-3">
      <h2 className="text-lg font-semibold">Kluczowe momenty</h2>
      {failed && (
        <LoadError
          message={`Nie udało się wczytać momentów: ${failed.message}`}
          onRetry={() => query.refetch()}
        />
      )}
      {canManage && explanation && <p className="text-sm text-text-muted">{explanation}</p>}
      {content &&
        (canManage && data?.review ? (
          <KeyMomentsReviewForm
            key={`${data.review.fingerprint}-${data.review.approvedAtUtc}`}
            content={content}
            review={data.review}
            saving={approve.isPending || revoke.isPending}
            onApprove={onApprove}
            onRevoke={onRevoke}
            onOpenRound={setReplayRound}
          />
        ) : (
          <KeyMomentsList content={content} onOpenRound={setReplayRound} />
        ))}
      {actionError && (
        <p role="alert" className="text-sm text-danger-400">
          {actionError.message}
        </p>
      )}
      {replayRound !== null && (
        <RoundReplayModal
          source="Match"
          sourceId={matchResultId}
          initialRound={replayRound}
          onClose={() => setReplayRound(null)}
        />
      )}
    </section>
  )
})
