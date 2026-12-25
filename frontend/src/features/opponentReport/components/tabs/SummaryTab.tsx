import { SectionError, SectionLoading } from '../../../../components/ui/SectionStates'
import type { OpponentReport, VetoFormat } from '../../../../services/opponentReportApi'
import { useIsCoachOrManager } from '../../../auth/hooks/useIsCoachOrManager'
import { useOpponentProfile } from '../../../opponents/hooks/useOpponents'
import { useOpponentDemoInsights } from '../../hooks/useOpponentDemoInsights'
import { hasOpponentData } from '../../vetoData'
import { DemoFindingsSection } from '../DemoFindingsSection'
import { InsightList } from '../InsightList'
import { OpponentAiSummaryPanel } from '../OpponentAiSummaryPanel'
import { TeamFormSection } from '../PlayersAndForm'
import { ReportToolbar } from '../ReportToolbar'
import { ConnectFaceit } from './ConnectFaceit'

/** "Najważniejsze": demo findings, the AI summary, FACEIT findings and form, and the FACEIT link last. */
export function SummaryTab({ report, format }: { report: OpponentReport; format: VetoFormat }) {
  const canManage = useIsCoachOrManager()
  const insights = useOpponentDemoInsights(report.opponentName)
  const { data: profile } = useOpponentProfile(report.opponentName)

  return (
    <>
      <ReportToolbar
        report={report}
        canManage={canManage}
        format={format}
        findings={insights.data?.findings ?? []}
      />
      {insights.isLoading && <SectionLoading label="Ładowanie wniosków z demek…" />}
      {insights.isError && <SectionError message="Nie udało się pobrać wniosków z demek." compact />}
      {insights.data && (
        <DemoFindingsSection
          opponentName={report.opponentName}
          insights={insights.data}
          matches={profile?.matches ?? []}
          canManage={canManage}
        />
      )}
      <OpponentAiSummaryPanel opponentName={report.opponentName} />
      {hasOpponentData(report) && <InsightList insights={report.insights} />}
      <TeamFormSection form={report.form} />
      <ConnectFaceit report={report} />
    </>
  )
}
