import { memo } from 'react'
import { Button } from '../../../components/ui/Button'
import type { KeyMomentsContent } from '../../../services/keyMomentsApi'
import { insightToneStyles } from '../labels'
import { RoundButtons } from './RoundButtons'

interface KeyMomentsListProps {
  content: KeyMomentsContent
  onOpenRound: (roundNumber: number) => void
  /** Moments unticked by the coach; checkboxes are shown only when `onToggle` is given. */
  unticked?: ReadonlySet<string>
  onToggle?: (momentId: string) => void
}

/** The moments and the round summaries, each moment with its replay. */
export const KeyMomentsList = memo(function KeyMomentsList({
  content,
  onOpenRound,
  unticked,
  onToggle,
}: KeyMomentsListProps) {
  const { moments, winnableRounds, untradedSummary } = content

  if (moments.length === 0 && winnableRounds.length === 0 && !untradedSummary) {
    return <p className="text-sm text-text-muted">Z tego meczu nie ma momentów do pokazania.</p>
  }

  return (
    <>
      <ul className="flex flex-col gap-2">
        {moments.map((moment) => (
          <li
            key={moment.id}
            className={`min-w-0 rounded-xl border p-3 break-words ${
              insightToneStyles[moment.kind === 'Loss' ? 'Negative' : 'Positive']
            }`}
          >
            <p className="font-medium">{moment.title}</p>
            <p className="mt-1 text-sm text-text-muted">{moment.detail}</p>
            <div className="mt-2 flex flex-wrap items-center justify-between gap-2">
              <Button
                variant="secondary"
                size="sm"
                aria-label={`Odtwórz rundę ${moment.roundNumber}: ${moment.title}`}
                onClick={() => onOpenRound(moment.roundNumber)}
              >
                Odtwórz
              </Button>
              {onToggle && (
                <label className="flex min-h-11 items-center gap-2 text-sm">
                  <input
                    type="checkbox"
                    className="size-5"
                    aria-label={`Pokaż drużynie: ${moment.title}`}
                    checked={!unticked?.has(moment.id)}
                    onChange={() => onToggle(moment.id)}
                  />
                  Pokaż drużynie
                </label>
              )}
            </div>
          </li>
        ))}
      </ul>
      {winnableRounds.length > 0 && (
        <div>
          <p className="text-sm">Rundy, które były do wygrania (mieliśmy co najmniej 75% szans):</p>
          <RoundButtons rounds={winnableRounds} onOpenRound={onOpenRound} />
        </div>
      )}
      {untradedSummary && <p className="text-sm text-text-muted">{untradedSummary}</p>}
    </>
  )
})
