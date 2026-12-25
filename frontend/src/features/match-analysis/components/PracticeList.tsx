import { memo } from 'react'
import type { PracticeItem } from '../../../services/matchSummaryApi'
import { RoundButtons } from './RoundButtons'

/** The numbered exercises of the summary, each with the insight and rounds it comes from. */
export const PracticeList = memo(function PracticeList({
  items,
  onOpenRound,
}: {
  items: PracticeItem[]
  onOpenRound: (roundNumber: number, title: string) => void
}) {
  if (items.length === 0) {
    return <p className="text-sm text-text-muted">Brak pilnych rzeczy do przećwiczenia po tym meczu.</p>
  }

  return (
    <ol className="flex list-decimal flex-col gap-3 pl-5">
      {items.map((item) => (
        <li key={item.code} className="min-w-0 break-words">
          <p className="font-medium">{item.title}</p>
          <p className="text-sm">{item.exercise}</p>
          <p className="mt-1 text-xs text-text-muted">Z meczu: {item.insightTitle}</p>
          <RoundButtons rounds={item.rounds} onOpenRound={(round) => onOpenRound(round, item.insightTitle)} />
        </li>
      ))}
    </ol>
  )
})
