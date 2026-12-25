import { memo } from 'react'
import { Button } from '../../../components/ui/Button'

/** The rounds behind a finding, each a button that opens its 2D replay. */
export const RoundButtons = memo(function RoundButtons({
  rounds,
  onOpenRound,
}: {
  rounds: number[]
  onOpenRound: (roundNumber: number) => void
}) {
  return (
    <div className="mt-2 flex flex-wrap items-center gap-1 text-xs">
      <span className="text-text-subtle">Rundy:</span>
      {rounds.map((round) => (
        <Button
          variant="secondary"
          className="min-w-11"
          key={round}
          type="button"
          aria-label={`Odtwórz rundę ${round}`}
          onClick={() => onOpenRound(round)}
        >
          {round}
        </Button>
      ))}
    </div>
  )
})
