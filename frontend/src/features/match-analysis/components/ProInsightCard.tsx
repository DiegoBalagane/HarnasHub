import { memo, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { Badge, type BadgeTone } from '../../../components/ui/Badge'
import type { InsightTone, ProTeamComparison, ProVerdict } from '../../../services/matchAnalysisApi'
import { demoCountText, insightToneStyles, proVerdictLabels } from '../labels'
import { RoundButtons } from './RoundButtons'
import { SmallSampleNote } from './SmallSampleNote'

const badgeTones: Record<ProVerdict, BadgeTone> = {
  Better: 'success',
  Worse: 'danger',
  Different: 'info',
  NoClearDifference: 'neutral',
  TooFewRounds: 'neutral',
  NoReference: 'neutral',
}

const verdictTones: Partial<Record<ProVerdict, InsightTone>> = { Better: 'Positive', Worse: 'Negative' }

interface ProInsightCardProps {
  comparison: ProTeamComparison
  /** The map the match or the statistics are about. */
  mapName: string | null | undefined
  /** Headline of the insight; the comparison's own name without it. */
  title?: string
  /** Sentences of the insight; a short one is made from the numbers without them. */
  detail?: string
  isSmallSample?: boolean
  rounds?: number[]
  onOpenRound?: (round: number) => void
  /** Ratings and other controls under the card. */
  children?: ReactNode
}

/** One comparison with pro teams: our number, theirs, what to do and how many pro demos it rests on. */
export const ProInsightCard = memo(function ProInsightCard({
  comparison,
  mapName,
  title,
  detail,
  isSmallSample,
  rounds,
  onOpenRound,
  children,
}: ProInsightCardProps) {
  const { verdict, ourText, proText, action, proDemos, allMaps, smallSample, code } = comparison
  const sentence =
    detail ?? (proText ? `${comparison.title}: u nas ${ourText}, u pro ${proText}.` : undefined)
  const scale = `${demoCountText(proDemos)} ${allMaps ? 'ze wszystkich map' : `z ${mapName ?? 'tej mapy'}`}`

  return (
    <li
      className={`@container min-w-0 rounded-xl border p-3 break-words ${insightToneStyles[verdictTones[verdict] ?? 'Neutral']}`}
    >
      <Badge tone={badgeTones[verdict]}>{proVerdictLabels[verdict]}</Badge>
      <p className="mt-1 font-medium">{title ?? comparison.title}</p>
      {isSmallSample && <SmallSampleNote />}
      {sentence && <p className="mt-1 text-sm text-text-muted">{sentence}</p>}
      <dl className="mt-2 grid gap-2 text-sm @xs:grid-cols-2">
        <div>
          <dt className="text-xs text-text-subtle">U nas</dt>
          <dd>{ourText}</dd>
        </div>
        <div>
          <dt className="text-xs text-text-subtle">U pro</dt>
          <dd>{proText ?? 'brak danych'}</dd>
        </div>
      </dl>
      {action && (
        <p className="mt-2 text-sm">
          <span className="font-medium">Zrób:</span> {action}
        </p>
      )}
      {action && verdict === 'Different' && code.startsWith('entry-') && mapName && (
        <Link
          to={`/playbook?tab=nades&map=${mapName}`}
          className="inline-flex min-h-11 items-center text-sm text-primary-400 underline"
        >
          Otwórz bibliotekę granatów
        </Link>
      )}
      {proText && (
        <p className="mt-2 flex flex-wrap items-center gap-2 text-xs text-text-subtle">
          {scale}
          {smallSample && <Badge tone="warning">Mało demek pro</Badge>}
        </p>
      )}
      {onOpenRound && rounds && rounds.length > 0 && (
        <RoundButtons rounds={rounds} onOpenRound={onOpenRound} />
      )}
      {children}
    </li>
  )
})
