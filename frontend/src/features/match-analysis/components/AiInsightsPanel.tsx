import { memo } from 'react'
import type { AiInsightStatus } from '../../../services/aiInsightsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { Button } from '../../../components/ui/Button'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useAiInsights } from '../hooks/useAiInsights'
import { aiStatusMessages } from '../labels'
import { AiReport } from './AiReport'
import { AiTrendList } from './AiTrendList'
import { LoadError } from './LoadError'
import { SectionLoading } from '../../../components/ui/SectionStates'

/** Statuses after which asking again can give a different answer. */
const canGenerate: readonly AiInsightStatus[] = ['NotGenerated', 'Failed', 'CostLimitExceeded']

/** Coach/Manager AI report section: loading, error, "AI off" and generation states around the per-player report. */
export const AiInsightsPanel = memo(function AiInsightsPanel({ matchResultId }: { matchResultId: string }) {
  const allowed = useIsCoachOrManager()
  const { query, generation } = useAiInsights(matchResultId, allowed)
  const report = query.data

  if (!allowed) {
    return null
  }

  // A generation that produced nothing leaves the stored report as "not generated", so its own status explains why.
  const lastRun = generation.result?.status
  const status = report?.status !== 'Ready' && lastRun && lastRun !== 'Ready' ? lastRun : report?.status

  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-lg font-semibold">Raport AI o graczach</h2>
      {query.isLoading && <SectionLoading label="Ładowanie raportu AI…" compact />}
      {query.error && (
        <LoadError
          message={`Nie udało się wczytać raportu AI: ${query.error.message}`}
          onRetry={() => query.refetch()}
        />
      )}
      {status && status !== 'Ready' && !generation.isBusy && (
        <p className="text-sm text-text-muted">{aiStatusMessages[status]}</p>
      )}

      {status && canGenerate.includes(status) && (
        <>
          <Button
            variant="secondary"
            className="self-start"
            disabled={generation.isBusy}
            onClick={() => generation.start()}
          >
            {generation.isBusy ? 'Generowanie w toku…' : 'Generuj wnioski AI'}
          </Button>
          <p className="text-xs text-text-subtle">
            Do Claude API trafią metryki i przebieg rund pod pseudonimami, bez nicków i identyfikatorów Steam.
            Wywołanie jest płatne.
          </p>
        </>
      )}
      <JobProgress job={generation.job} isStarting={generation.isStarting} error={generation.error} />

      {status === 'Ready' && report && <AiReport matchResultId={matchResultId} report={report} />}
      {status !== 'Ready' && !!report?.players.length && (
        <AiTrendList matchResultId={matchResultId} players={report.players} />
      )}
    </section>
  )
})
