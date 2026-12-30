import { Link } from 'react-router-dom'
import type { OpponentFinding } from '../../../services/opponentDemoInsightsApi'
import type { OpponentReport, VetoFormat } from '../../../services/opponentReportApi'
import { Button } from '../../../components/ui/Button'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useCreateMatchPlan, useRefreshOpponentReport } from '../hooks/useOpponentReport'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })

/** Props of {@link ReportToolbar}. */
interface ReportToolbarProps {
  report: OpponentReport
  canManage: boolean
  format: VetoFormat
  /** Demo findings written into the match plan. */
  findings: OpponentFinding[]
}

/** FACEIT data freshness and "Odśwież dane" for a linked opponent, "Utwórz plan meczu" when a match is scheduled (otherwise the staff
 * reads how to get there). */
export function ReportToolbar({ report, canManage, format, findings }: ReportToolbarProps) {
  const refresh = useRefreshOpponentReport(report.opponentName)
  const createPlan = useCreateMatchPlan()
  const syncedAt = report.dataSyncedAtUtc

  if (!report.link && !canManage) return null

  return (
    <div className="flex min-w-0 flex-col gap-3 rounded-xl bg-surface-card p-4 text-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        {report.link && (
          <p className="text-text-muted">
            {syncedAt
              ? `Dane z FACEIT: ${dateFormatter.format(new Date(syncedAt))}`
              : 'Dane z FACEIT nie były jeszcze pobrane'}
            {' · '}
            {report.theirTeamGames} meczów drużynowych rywala, {report.theirSoloGames} solo · naszych graczy z
            kontem FACEIT: {report.ourLinkedPlayers}
          </p>
        )}
        {canManage && (
          <div className="flex flex-wrap gap-2">
            {report.link && report.faceitConfigured && (
              <Button variant="secondary" onClick={() => refresh.start()} disabled={refresh.isBusy}>
                {refresh.isBusy ? 'Pobieranie…' : 'Odśwież dane'}
              </Button>
            )}
            {report.nextEventId && (
              <Button
                onClick={() => createPlan.mutate({ report, format, findings })}
                disabled={createPlan.isPending}
                title={`Dopisze wnioski do planu meczu z ${dateFormatter.format(new Date(report.nextEventAtUtc ?? ''))}`}
              >
                Utwórz plan meczu
              </Button>
            )}
          </div>
        )}
      </div>
      {canManage && !report.nextEventId && (
        <p className="text-text-muted">
          Dodaj mecz z tym rywalem w{' '}
          <Link to="/calendar" className="underline">
            Kalendarzu
          </Link>
          , żeby utworzyć plan.
        </p>
      )}
      {report.link && !report.faceitConfigured && (
        <p className="text-warning-300">
          Integracja z FACEIT nie jest skonfigurowana na serwerze — raport pokazuje tylko wcześniej zapisane
          dane.
        </p>
      )}
      <JobProgress job={refresh.job} isStarting={refresh.isStarting} error={refresh.error} />
      {createPlan.isError && <p className="text-danger-400">{createPlan.error.message}</p>}
      {createPlan.isSuccess && (
        <p className="text-success-400">
          Zapisano w planie meczu —{' '}
          <Link to={`/calendar?event=${createPlan.data.eventId}`} className="underline">
            otwórz wydarzenie
          </Link>
          .
        </p>
      )}
    </div>
  )
}
