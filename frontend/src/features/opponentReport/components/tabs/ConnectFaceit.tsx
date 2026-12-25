import { EmptyState } from '../../../../components/ui/EmptyState'
import type { OpponentReport } from '../../../../services/opponentReportApi'
import { useIsCoachOrManager } from '../../../auth/hooks/useIsCoachOrManager'
import { FaceitLinkForm } from '../FaceitLinkForm'

/** The FACEIT link form (coach/manager) or, without a link, what a player can expect. */
export function ConnectFaceit({ report }: { report: OpponentReport }) {
  const canManage = useIsCoachOrManager()

  if (canManage) {
    return report.faceitConfigured ? (
      <FaceitLinkForm opponentName={report.opponentName} link={report.link} />
    ) : null
  }

  return report.link ? null : (
    <EmptyState
      icon="link"
      title="Przeciwnik nie jest połączony z FACEIT."
      description="Trener może wkleić link do ich drużyny, wtedy dojdą dane z FACEIT."
    />
  )
}
