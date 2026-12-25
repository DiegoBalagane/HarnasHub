import { memo } from 'react'
import { Button } from '../../../components/ui/Button'
import type { OpponentAiStatus } from '../../../services/opponentDemoInsightsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { JobProgress } from '../../jobs/components/JobProgress'
import { metricLabel, opponentAiStatusMessages } from '../demoLabels'
import { useOpponentAiSummary } from '../hooks/useOpponentAiSummary'
import { confidenceLabels } from '../labels'

/** Statuses after which asking again can give a different answer. */
const canGenerate: readonly OpponentAiStatus[] = ['NotGenerated', 'Failed', 'CostLimitExceeded']

/** The AI summary of the opponent: the whole team reads a ready one, only coach/manager generate it. */
export const OpponentAiSummaryPanel = memo(function OpponentAiSummaryPanel({
  opponentName,
}: {
  opponentName: string
}) {
  const canManage = useIsCoachOrManager()
  const { query, generation } = useOpponentAiSummary(opponentName)
  const summary = query.data

  // A run that produced nothing leaves the stored summary as "not generated", so its own status explains why.
  const lastRun = generation.result?.status
  const status =
    summary?.status === 'NotGenerated' && lastRun && lastRun !== 'Ready' ? lastRun : summary?.status

  if (!status || status === 'NotConfigured') return null
  if (!canManage && (status !== 'Ready' || !summary?.points.length)) return null

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-medium">Podsumowanie AI</h2>

      {status !== 'Ready' && !generation.isBusy && (
        <p className="text-sm text-text-muted">{opponentAiStatusMessages[status]}</p>
      )}
      {status === 'Ready' && summary?.points.length === 0 && (
        <p className="text-sm text-text-muted">AI nie wskazało nic ponad wnioski z demek.</p>
      )}
      {status === 'Ready' && !!summary?.points.length && (
        <ul className="flex flex-col gap-1.5">
          {summary.points.map((point) => (
            <li
              key={point.text}
              className="min-w-0 rounded-xl border border-surface-border bg-surface-card px-3 py-2 text-sm break-words"
            >
              {point.text}
              <span className="mt-1 block text-xs text-text-muted">
                {point.evidence
                  .map((item) => `${metricLabel(item.id)} ${item.count}/${item.sample}`)
                  .join(' · ')}
                {' · '}pewność {confidenceLabels[point.confidence]}
              </span>
            </li>
          ))}
        </ul>
      )}

      {canManage && canGenerate.includes(status) && (
        <>
          <Button
            variant="secondary"
            className="self-start"
            disabled={generation.isBusy}
            onClick={() => generation.start()}
          >
            {generation.isBusy ? 'Generowanie w toku…' : 'Generuj podsumowanie AI'}
          </Button>
          <p className="text-xs text-text-subtle">
            Do Claude API trafią tylko liczby o drużynie (cele, ustawienia, ekonomia) — bez nazwy rywala,
            nicków, identyfikatorów Steam i notatek. Wywołanie jest płatne.
          </p>
        </>
      )}
      <JobProgress job={generation.job} isStarting={generation.isStarting} error={generation.error} />
    </section>
  )
})
