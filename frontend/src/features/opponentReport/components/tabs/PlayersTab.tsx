import { SectionError, SectionLoading } from '../../../../components/ui/SectionStates'
import type { OpponentReport } from '../../../../services/opponentReportApi'
import { useIsCoachOrManager } from '../../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../../auth/stores/useAuthStore'
import { useOpponentDemoInsights } from '../../hooks/useOpponentDemoInsights'
import { hasOpponentData } from '../../vetoData'
import { ActiveLineupSection } from '../ActiveLineupSection'
import { IndividualFormSection } from '../IndividualFormSection'
import { OpponentPlayersSection } from '../OpponentPlayersSection'
import { PlayersToWatch } from '../PlayersAndForm'
import { ConnectFaceit } from './ConnectFaceit'

/** "Gracze": the lineup, the players seen in demos, then the FACEIT sections. */
export function PlayersTab({ report }: { report: OpponentReport }) {
  const canManage = useIsCoachOrManager()
  const isManager = useAuthStore((state) => state.role === 'Manager')
  const insights = useOpponentDemoInsights(report.opponentName)

  return (
    <>
      {report.activeLineup && <ActiveLineupSection lineup={report.activeLineup} />}
      {insights.isLoading && <SectionLoading label="Ładowanie graczy z demek…" />}
      {insights.isError && <SectionError message="Nie udało się pobrać graczy z demek." compact />}
      {insights.data && (
        <OpponentPlayersSection
          opponentName={report.opponentName}
          players={insights.data.players}
          faceitConfigured={report.faceitConfigured}
          canManage={canManage}
        />
      )}
      <PlayersToWatch maps={report.playersToWatch} />
      {hasOpponentData(report) && (
        <IndividualFormSection
          form={report.individualForm}
          unresolved={report.unresolvedOurPlayers}
          canSetNickname={isManager}
        />
      )}
      {!hasOpponentData(report) && <ConnectFaceit report={report} />}
    </>
  )
}
