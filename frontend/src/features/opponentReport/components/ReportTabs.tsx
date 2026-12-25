import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { OpponentReport, VetoFormat } from '../../../services/opponentReportApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { VetoSuggestionPanel } from '../../veto/components/VetoSuggestionPanel'
import { useOpponentReport } from '../hooks/useOpponentReport'
import { ActiveLineupSection } from './ActiveLineupSection'
import { FaceitLinkForm } from './FaceitLinkForm'
import { IndividualFormSection } from './IndividualFormSection'
import { InsightList } from './InsightList'
import { MapMatrix } from './MapMatrix'
import { MapTendenciesSection } from './MapTendenciesSection'
import { OpponentDemosSection } from './OpponentDemosSection'
import { PlayersToWatch, TeamFormSection } from './PlayersAndForm'
import { ReportToolbar } from './ReportToolbar'
import { VetoPlanSection } from './VetoPlanSection'

interface ReportTabsProps {
  name: string
  tab: 'summary' | 'maps' | 'players' | 'demos'
  format: VetoFormat
  onFormatChange: (format: VetoFormat) => void
}

/** Whether FACEIT gave us anything about them; without it no advantage or recommendation is shown. */
function hasOpponentData(report: OpponentReport): boolean {
  return report.theirTeamGames + report.theirSoloGames > 0
}

/** The report about one opponent, one section group per tab. */
export function ReportTabs({ name, tab, format, onFormatChange }: ReportTabsProps) {
  const canManage = useIsCoachOrManager()
  const isManager = useAuthStore((state) => state.role === 'Manager')
  const { data: report, isLoading, isError } = useOpponentReport(name)

  if (isLoading) return <SectionLoading label="Ładowanie raportu…" />
  if (isError || !report) return <SectionError message="Nie udało się pobrać raportu przeciwnika." />

  const hasData = hasOpponentData(report)
  const connect = (
    <>
      {canManage && report.faceitConfigured && (
        <FaceitLinkForm opponentName={report.opponentName} link={report.link} />
      )}
      {!report.link && !canManage && (
        <EmptyState
          icon="link"
          title="Przeciwnik nie jest połączony z FACEIT."
          description="Trener wklei link do ich drużyny i pojawi się raport."
        />
      )}
    </>
  )

  if (tab === 'demos') {
    return (
      <>
        <MapTendenciesSection
          opponentName={report.opponentName}
          tendencies={report.tendencies ?? []}
          canManage={canManage}
        />
        <OpponentDemosSection
          opponentName={report.opponentName}
          canManage={canManage}
          recentGames={report.form?.lastGames}
        />
      </>
    )
  }

  if (tab === 'maps') {
    return (
      <>
        {hasData ? (
          <>
            <MapMatrix
              maps={report.maps}
              comfort={report.individualForm?.theirs.mapComfort}
              lineup={report.activeLineup}
            />
            <VetoPlanSection plans={report.vetoPlans} format={format} onFormatChange={onFormatChange} />
          </>
        ) : (
          connect
        )}
        <VetoSuggestionPanel opponentName={report.opponentName} />
      </>
    )
  }

  if (tab === 'players') {
    return (
      <>
        {report.activeLineup && <ActiveLineupSection lineup={report.activeLineup} />}
        {!hasData && connect}
        <PlayersToWatch maps={report.playersToWatch} />
        <IndividualFormSection
          form={report.individualForm}
          unresolved={report.unresolvedOurPlayers}
          canSetNickname={isManager}
        />
      </>
    )
  }

  return (
    <>
      {connect}
      <ReportToolbar report={report} canManage={canManage} format={format} />
      {hasData && <InsightList insights={report.insights} />}
      <TeamFormSection form={report.form} />
    </>
  )
}
