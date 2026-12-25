import { memo } from 'react'

/** One round of the scoreboard strip. */
export interface RoundMark {
  number: number
  side: 'T' | 'CT'
  won: boolean
}

interface RoundStripProps {
  rounds: readonly RoundMark[]
  selected?: number
  /** Makes each mark a button; without it the strip is a picture. */
  onSelect?: (round: number) => void
  size?: 'sm' | 'lg'
  /** A gap is drawn after this many rounds (the half). */
  halfLength?: number
}

const describe = (round: RoundMark) =>
  `Runda ${round.number}, ${round.side}, ${round.won ? 'wygrana' : 'przegrana'}`

/** The app's signature strip: one bar per round in the side's colour, tall when won, short when lost. */
export const RoundStrip = memo(function RoundStrip({
  rounds,
  selected,
  onSelect,
  size = 'sm',
  halfLength = 12,
}: RoundStripProps) {
  const gap = (index: number) => (index === halfLength ? 'ml-1.5' : '')
  const strip = (
    <div
      role={onSelect ? 'group' : 'img'}
      aria-label={
        onSelect ? 'Rundy' : `Rundy: ${rounds.filter((r) => r.won).length} wygranych z ${rounds.length}`
      }
      className={`flex w-full min-w-0 items-end gap-px ${size === 'lg' ? 'h-11' : 'h-5'}`}
    >
      {rounds.map((round, index) => {
        const bar = (
          <span
            className={`anim-bar block w-full rounded-sm ${round.side === 'T' ? 'bg-side-t' : 'bg-side-ct'} ${round.won ? 'h-full' : 'h-2/5'}`}
            style={{ animationDelay: `${index * 8}ms` }}
          />
        )
        const frame = `flex h-full min-w-0 flex-1 items-end ${size === 'sm' ? 'max-w-2' : ''} ${gap(index)}`

        return onSelect ? (
          <button
            key={round.number}
            type="button"
            aria-label={describe(round)}
            title={describe(round)}
            aria-current={selected === round.number ? 'true' : undefined}
            onClick={() => onSelect(round.number)}
            className={`${frame} rounded-sm ${selected === round.number ? 'bg-surface-raised outline-1 outline-text' : 'hover:bg-surface-raised'}`}
          >
            {bar}
          </button>
        ) : (
          <span key={round.number} className={frame}>
            {bar}
          </span>
        )
      })}
    </div>
  )

  if (size === 'sm') return strip

  return (
    <div className="flex w-full min-w-0 flex-col gap-1">
      <div aria-hidden="true" className="flex gap-px text-[0.625rem] leading-none text-text-muted">
        {rounds.map((round, index) => (
          <span key={round.number} className={`w-0 flex-1 whitespace-nowrap ${gap(index)}`}>
            {index === halfLength || round.side !== rounds[index - 1]?.side ? round.side : ''}
          </span>
        ))}
      </div>
      {strip}
      <p className="text-xs text-text-subtle">Wysoki słupek — wygrana runda, niski — przegrana.</p>
    </div>
  )
})

/** Two-colour proportion of a score, for matches without round data. */
export const ScoreBar = memo(function ScoreBar({ us, them }: { us: number; them: number }) {
  return (
    <div
      role="img"
      aria-label={`Wynik ${us} do ${them}`}
      className="flex h-1.5 w-full gap-px overflow-hidden rounded-full bg-surface-raised"
    >
      <span className="bg-success-500" style={{ flexGrow: us }} />
      <span className="bg-danger-500" style={{ flexGrow: them }} />
    </div>
  )
})
