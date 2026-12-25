import { SectionError, SectionLoading } from '../../../../components/ui/SectionStates'
import type { OpponentReport } from '../../../../services/opponentReportApi'
import { useIsCoachOrManager } from '../../../auth/hooks/useIsCoachOrManager'
import { useOpponentDemoInsights } from '../../hooks/useOpponentDemoInsights'
import { useOpponentDemos } from '../../hooks/useOpponentDemos'
import { AddDemosPanel } from '../AddDemosPanel'
import { DemoSourceList } from '../DemoSourceList'
import { MapTendenciesSection } from '../MapTendenciesSection'

/** "Demki": the list first, then adding demos, the per-map details last. */
export function DemosTab({ report }: { report: OpponentReport }) {
  const canManage = useIsCoachOrManager()
  const insights = useOpponentDemoInsights(report.opponentName)
  const demos = useOpponentDemos(report.opponentName)

  return (
    <>
      <section className="flex flex-col gap-3">
        <h2 className="text-lg font-semibold">Demki rywala</h2>
        {(insights.isLoading || demos.isLoading) && <SectionLoading label="Ładowanie demek…" compact />}
        {(insights.isError || demos.isError) && (
          <SectionError message="Nie udało się pobrać listy demek." compact />
        )}
        {insights.data && !insights.data.summary.storageConfigured && (
          <p className="text-sm text-warning-300">
            Magazyn plików nie jest skonfigurowany — liczą się tylko dane zapisane w bazie.
          </p>
        )}
        {insights.data && demos.data && (
          <DemoSourceList
            opponentName={report.opponentName}
            sources={insights.data.sources}
            demos={demos.data.demos}
            canManage={canManage}
          />
        )}
      </section>
      {canManage && demos.data && insights.data && (
        <AddDemosPanel
          opponentName={report.opponentName}
          demos={demos.data}
          recentGames={report.form?.lastGames}
          defaultOpen={insights.data.sources.length === 0}
        />
      )}
      <MapTendenciesSection
        opponentName={report.opponentName}
        tendencies={insights.data?.maps ?? []}
        canManage={canManage}
      />
    </>
  )
}
