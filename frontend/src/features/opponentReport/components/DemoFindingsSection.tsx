import { memo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Button } from '../../../components/ui/Button'
import { EmptyState } from '../../../components/ui/EmptyState'
import type { OpponentDemoInsights } from '../../../services/opponentDemoInsightsApi'
import type { OpponentMatch } from '../../../services/opponentsApi'
import { findingCategoryLabels, findingEvidence, plural } from '../demoLabels'

/** Findings shown before "Pokaż wszystkie". */
const VISIBLE_FINDINGS = 8

/** Fewest rounds any rule needs (AntiStratRules.MinRounds). */
const MIN_ROUNDS = 6

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

interface DemoFindingsSectionProps {
  opponentName: string
  insights: OpponentDemoInsights
  /** Our recorded matches against them, linked when none of them has a demo. */
  matches: OpponentMatch[]
  canManage: boolean
}

/** "Najważniejsze": the conclusions from the demos with their samples, or what to do to get some. */
export const DemoFindingsSection = memo(function DemoFindingsSection({
  opponentName,
  insights,
  matches,
  canManage,
}: DemoFindingsSectionProps) {
  const [showAll, setShowAll] = useState(false)
  const { summary, findings, sources } = insights
  const demosTab = `?${new URLSearchParams({ name: opponentName, tab: 'demos' })}`
  const toDemos = (label: string) => (
    <Link to={demosTab} className="inline-flex min-h-11 items-center text-sm text-primary-400 underline">
      {label}
    </Link>
  )
  const askCoach = 'Poproś trenera o dodanie demek.'

  if (sources.length === 0 && summary.matches === 0) {
    return (
      <EmptyState
        icon="inbox"
        title="Nie mamy jeszcze demek tego rywala"
        description={canManage ? undefined : askCoach}
        action={canManage ? toDemos('Dodaj demki') : undefined}
      />
    )
  }

  if (sources.length === 0) {
    return (
      <section className="flex flex-col gap-2 rounded-xl bg-surface-card p-4 text-sm">
        <p>
          Graliście z nimi {summary.matches} {plural(summary.matches, 'raz', 'razy', 'razy')}, żaden mecz nie
          ma demki
        </p>
        <ul className="flex flex-col">
          {matches.map((match) => (
            <li key={match.matchResultId}>
              <Link
                to={`/results/${match.matchResultId}`}
                className="inline-flex min-h-11 items-center text-primary-400 hover:underline"
              >
                {match.mapName ?? 'bez mapy'} {match.ourScore}:{match.opponentScore} ·{' '}
                {dateFormatter.format(new Date(match.playedAtUtc))}
              </Link>
            </li>
          ))}
        </ul>
        {canManage ? toDemos('Dodaj demki') : <p className="text-text-muted">{askCoach}</p>}
      </section>
    )
  }

  if (findings.length === 0) {
    const title =
      summary.includedDemos === 0
        ? 'Żadna demka tego rywala jeszcze się nie liczy'
        : summary.rounds < MIN_ROUNDS
          ? `Za mało rund na wnioski (${summary.rounds})`
          : `Brak wyraźnych tendencji w ${summary.rounds} rundach`

    return <EmptyState icon="inbox" title={title} action={toDemos('Przejdź do demek')} />
  }

  const visible = showAll ? findings : findings.slice(0, VISIBLE_FINDINGS)

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-medium">Najważniejsze</h2>
      <ul className="flex flex-col gap-1.5">
        {visible.map((finding) => (
          <li
            key={finding.key}
            className="min-w-0 rounded-xl border border-surface-border bg-surface-card px-3 py-2 text-sm break-words"
          >
            <span className="mr-2 rounded bg-surface-raised px-1.5 py-0.5 text-xs">
              {[finding.mapName, findingCategoryLabels[finding.category]].filter(Boolean).join(' · ')}
            </span>
            {finding.text}
            <span className="mt-1 block text-xs text-text-muted">{findingEvidence(finding)}</span>
          </li>
        ))}
      </ul>
      {!showAll && findings.length > VISIBLE_FINDINGS && (
        <Button variant="secondary" className="self-start" onClick={() => setShowAll(true)}>
          Pokaż wszystkie ({findings.length})
        </Button>
      )}
    </section>
  )
})
