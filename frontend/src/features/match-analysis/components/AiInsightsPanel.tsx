import { memo } from 'react'
import type { AiInsightStatus } from '../../../services/aiInsightsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useAiInsights } from '../hooks/useAiInsights'
import { aiStatusMessages } from '../labels'
import { AiReport } from './AiReport'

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
      {query.isLoading && <p className="text-sm text-neutral-400">Ładowanie raportu AI…</p>}
      {query.error && (
        <div role="alert" className="flex flex-wrap items-center gap-2 text-sm text-danger-400">
          <p>Nie udało się wczytać raportu AI: {query.error.message}</p>
          <button
            type="button"
            onClick={() => query.refetch()}
            className="rounded-md border border-neutral-800 px-3 py-1.5 text-neutral-300 hover:border-neutral-600"
          >
            Spróbuj ponownie
          </button>
        </div>
      )}
      {status && status !== 'Ready' && !generation.isBusy && (
        <p className="text-sm text-neutral-400">{aiStatusMessages[status]}</p>
      )}

      {status && canGenerate.includes(status) && (
        <>
          <button
            type="button"
            disabled={generation.isBusy}
            onClick={() => generation.start()}
            className="self-start rounded-md border border-neutral-800 px-3 py-1.5 text-sm text-primary-400 transition hover:border-neutral-600 disabled:opacity-50"
          >
            {generation.isBusy ? 'Generowanie w toku…' : 'Generuj wnioski AI'}
          </button>
          <p className="text-xs text-neutral-500">
            Do Claude API trafią metryki i przebieg rund pod pseudonimami, bez nicków i SteamID. Wywołanie
            jest płatne.
          </p>
        </>
      )}
      <JobProgress job={generation.job} isStarting={generation.isStarting} error={generation.error} />

      {status === 'Ready' && report && <AiReport matchResultId={matchResultId} report={report} />}
    </section>
  )
})
