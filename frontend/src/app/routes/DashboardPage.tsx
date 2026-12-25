import { PageHeader } from '../../components/ui/PageHeader'
import { DashboardSummary } from '../../features/dashboard/components/DashboardSummary'
import { SteamConnectBanner } from '../../features/roster/components/SteamConnectBanner'

export function DashboardPage() {
  return (
    <>
      <PageHeader title="Dashboard" />
      <SteamConnectBanner />
      <DashboardSummary />
    </>
  )
}
