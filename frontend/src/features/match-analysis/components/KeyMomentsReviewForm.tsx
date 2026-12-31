import { memo, useCallback, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { KeyMomentsContent, KeyMomentsReview } from '../../../services/keyMomentsApi'
import { KeyMomentsList } from './KeyMomentsList'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface KeyMomentsReviewFormProps {
  content: KeyMomentsContent
  review: KeyMomentsReview
  saving: boolean
  onApprove: (fingerprint: string, momentIds: string[]) => void
  onRevoke: () => void
  onOpenRound: (roundNumber: number) => void
}

function statusLine({ approved, outdated, approvedAtUtc, approvedByName }: KeyMomentsReview): string {
  if (approved && approvedAtUtc) {
    const who = approvedByName ? ` przez ${approvedByName}` : ''
    return `Drużyna widzi wybrane momenty. Udostępnione ${new Date(approvedAtUtc).toLocaleDateString('pl-PL')}${who}.`
  }

  return outdated
    ? 'Poprzednie udostępnienie przestało obowiązywać, bo zmieniły się dane meczu lub model. Sprawdź i udostępnij ponownie.'
    : 'Drużyna jeszcze tego nie widzi.'
}

/** What a coach or manager sees: the moments with ticks, and sharing them with the team or taking them back. */
export const KeyMomentsReviewForm = memo(function KeyMomentsReviewForm({
  content,
  review,
  saving,
  onApprove,
  onRevoke,
  onOpenRound,
}: KeyMomentsReviewFormProps) {
  const [unticked, setUnticked] = useState<ReadonlySet<string>>(() => new Set(review.hiddenMomentIds))
  const toggle = useCallback(
    (id: string) =>
      setUnticked((current) => {
        const next = new Set(current)
        if (!next.delete(id)) next.add(id)
        return next
      }),
    [],
  )

  const selected = content.moments.filter((m) => !unticked.has(m.id)).map((m) => m.id)
  const changed =
    unticked.size !== review.hiddenMomentIds.length || review.hiddenMomentIds.some((id) => !unticked.has(id))
  useUnsavedWork(changed)

  return (
    <>
      <p className="text-sm text-text-muted">{statusLine(review)}</p>
      {!review.testedOnOwnMatches && (
        <p className="rounded-xl bg-warning-500/10 p-3 text-sm text-warning-300">
          Model nie był jeszcze sprawdzony na naszych meczach.
        </p>
      )}
      {review.ownMatchesWarning && (
        <p className="rounded-xl bg-warning-500/10 p-3 text-sm text-warning-300">
          Na naszych meczach model myli się bardziej niż prosta tabela. Kluczowe momenty sprawdzaj uważniej.
        </p>
      )}
      <KeyMomentsList content={content} onOpenRound={onOpenRound} unticked={unticked} onToggle={toggle} />
      <p className="text-xs text-text-subtle">
        Odznaczone momenty znikają też z podsumowań, które widzi drużyna.
      </p>
      <div className="flex flex-wrap gap-2">
        {(!review.approved || changed) && (
          <Button disabled={saving} onClick={() => onApprove(review.fingerprint, selected)}>
            {review.approved ? 'Zapisz wybór' : 'Udostępnij drużynie'}
          </Button>
        )}
        {(review.approved || review.outdated) && (
          <Button variant="secondary" disabled={saving} onClick={onRevoke}>
            Cofnij udostępnienie
          </Button>
        )}
      </div>
    </>
  )
})
