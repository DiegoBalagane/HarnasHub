import { PageHeader } from '../../components/ui/PageHeader'
import { DashboardSummary } from '../../features/dashboard/components/DashboardSummary'

const dayFormatter = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'long' })

/** Home screen: what the signed-in member can see and answer today. */
export function DashboardPage() {
  return (
    <>
      <PageHeader title={`Dzisiaj, ${dayFormatter.format(new Date())}`} />
      <DashboardSummary />
    </>
  )
}
