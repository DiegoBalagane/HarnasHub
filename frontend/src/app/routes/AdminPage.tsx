import { Navigate, useSearchParams } from 'react-router-dom'
import { PageHeader } from '../../components/ui/PageHeader'
import { Tabs, type TabItem } from '../../components/ui/Tabs'
import { IntegrationsTab } from '../../features/admin/components/IntegrationsTab'
import { PinColorAssignmentPanel } from '../../features/admin/components/PinColorAssignmentPanel'
import { StatsRecalculationTab } from '../../features/admin/components/StatsRecalculationTab'
import { StorageOwnershipWarning } from '../../features/admin/components/StorageOwnershipWarning'
import { UsersTab } from '../../features/admin/components/UsersTab'
import { useAuthStore } from '../../features/auth/stores/useAuthStore'
import { ProDemosTab } from '../../features/proDemos/components/ProDemosTab'
import { ModelTab } from '../../features/roundModel/components/ModelTab'

type AdminTab = 'users' | 'pins' | 'integrations' | 'model' | 'pro-demos' | 'stats'

const tabs: readonly TabItem<AdminTab>[] = [
  { id: 'users', label: 'Użytkownicy' },
  { id: 'pins', label: 'Kolory pinezek' },
  { id: 'integrations', label: 'Integracje' },
  { id: 'model', label: 'Model rund' },
  { id: 'pro-demos', label: 'Demki pro' },
  { id: 'stats', label: 'Przeliczanie statystyk' },
]

/** Manager-only admin panel (accounts, pin colours, integration status, round model, pro demos, stat recalculation); everyone else is redirected to the dashboard. */
export function AdminPage() {
  const role = useAuthStore((state) => state.role)
  const [searchParams, setSearchParams] = useSearchParams()
  const tab = tabs.find((candidate) => candidate.id === searchParams.get('tab'))?.id ?? 'users'

  if (role !== 'Manager') {
    return <Navigate to="/dashboard" replace />
  }

  return (
    <div className="flex flex-col gap-4">
      <PageHeader title="Panel admina" />
      <StorageOwnershipWarning />
      <Tabs tabs={tabs} value={tab} onChange={(id) => setSearchParams({ tab: id })} idBase="admin" />
      <div id="admin-panel" role="tabpanel" aria-labelledby={`admin-tab-${tab}`}>
        {tab === 'users' && <UsersTab />}
        {tab === 'pins' && <PinColorAssignmentPanel />}
        {tab === 'integrations' && <IntegrationsTab />}
        {tab === 'model' && <ModelTab />}
        {tab === 'pro-demos' && <ProDemosTab />}
        {tab === 'stats' && <StatsRecalculationTab />}
      </div>
    </div>
  )
}
