import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { adminApi } from '../../../services/adminApi'
import { RecalculationReportView } from './RecalculationReportView'

/** "Statystyki" tab: previews and, after an explicit confirmation, applies a recount of demo statistics. */
export function StatsRecalculationTab() {
  const queryClient = useQueryClient()
  const [hasBackup, setHasBackup] = useState(false)
  const [confirming, setConfirming] = useState(false)
  const run = useMutation({
    mutationFn: adminApi.recalculateStats,
    onSettled: (_report, _error, apply) => {
      setConfirming(false)
      setHasBackup(false)
      if (apply) return queryClient.invalidateQueries()
    },
  })
  const report = run.data
  const canApply = report !== undefined && !report.applied && report.changes.length > 0

  return (
    <div className="flex max-w-3xl flex-col items-start gap-3">
      <p className="text-sm text-text-muted">
        Liczy od nowa statystyki zawodników (K/D/A, KAST, pierwsze zabójstwa rundy i Ocenę HarnasHub) z
        zapisanych demek, według obecnych zasad. Samo nic się nie zmienia: najpierw zobaczysz podgląd.
      </p>
      <Button
        variant="secondary"
        onClick={() => run.mutate(false)}
        isLoading={run.isPending && run.variables === false}
      >
        Pokaż, co się zmieni
      </Button>
      {run.isError && (
        <p role="alert" className="text-sm text-danger-400">
          {run.error.message}
        </p>
      )}

      {report && (
        <>
          <p role="status" className="text-sm text-text">
            {report.applied ? 'Zapisano. ' : 'Podgląd, nic nie zapisano. '}
            Sprawdzone mecze: {report.matchesChecked}. Zmienione wyniki zawodników: {report.changes.length}.
            Pominięte: {report.skipped.length}.
          </p>
          <div className="w-full">
            <RecalculationReportView report={report} />
          </div>
        </>
      )}

      {canApply && (
        <Card className="flex flex-col items-start gap-2">
          <p className="text-sm text-text">
            Zapisu nie da się cofnąć w aplikacji. Najpierw zrób kopię bazy (na Railway: serwis Postgres →
            Backups).
          </p>
          <label className="flex min-h-11 items-center gap-2 text-sm text-text">
            <input
              type="checkbox"
              checked={hasBackup}
              onChange={(event) => setHasBackup(event.target.checked)}
            />
            Mam świeżą kopię bazy
          </label>
          <Button variant="danger" disabled={!hasBackup} onClick={() => setConfirming(true)}>
            Zastosuj zmiany
          </Button>
        </Card>
      )}

      {confirming && report && (
        <ConfirmDialog
          title="Zapisać przeliczone statystyki?"
          message={`Zmienione wyniki zawodników: ${report.changes.length}. Stare wartości zostaną nadpisane.`}
          confirmLabel="Zapisz"
          confirmingLabel="Zapisywanie…"
          isConfirming={run.isPending}
          onConfirm={() => run.mutate(true)}
          onCancel={() => setConfirming(false)}
        />
      )}
    </div>
  )
}
