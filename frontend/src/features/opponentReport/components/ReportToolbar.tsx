import { Link } from 'react-router-dom'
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
}

/** Data freshness, "Odśwież dane" and "Utwórz plan meczu" (only when a match against them is scheduled). */
export function ReportToolbar({ report, canManage, format }: ReportToolbarProps) {
  const refresh = useRefreshOpponentReport(report.opponentName)
  const createPlan = useCreateMatchPlan()
  const syncedAt = report.dataSyncedAtUtc

  return (
    <div className="flex min-w-0 flex-col gap-3 rounded-xl bg-surface-card p-4 text-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="text-text-muted">
          {syncedAt
            ? `Dane z FACEIT: ${dateFormatter.format(new Date(syncedAt))}`
            : 'Dane z FACEIT nie były jeszcze pobrane'}
          {' · '}
          {report.theirTeamGames} meczów drużynowych rywala, {report.theirSoloGames} solo · nas na FACEIT:{' '}
          {report.ourLinkedPlayers}
        </p>
        {canManage && (
          <div className="flex flex-wrap gap-2">
            {report.link && report.faceitConfigured && (
              <Button variant="secondary" onClick={() => refresh.start()} disabled={refresh.isBusy}>
                {refresh.isBusy ? 'Pobieranie…' : 'Odśwież dane'}
              </Button>
            )}
            {report.nextEventId && (
              <Button
                onClick={() => createPlan.mutate({ report, format })}
                disabled={createPlan.isPending}
                title={`Dopisze TL;DR i veto ${format.toUpperCase()} do planu meczu z ${dateFormatter.format(new Date(report.nextEventAtUtc ?? ''))}`}
              >
                Utwórz plan meczu
              </Button>
            )}
          </div>
        )}
      </div>
      {!report.faceitConfigured && (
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
