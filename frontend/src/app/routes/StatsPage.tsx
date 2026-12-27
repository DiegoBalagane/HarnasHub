import { useSearchParams } from 'react-router-dom'
import { PageHeader } from '../../components/ui/PageHeader'
import { Tabs, type TabItem } from '../../components/ui/Tabs'
import { AddDemoEmptyState } from '../../features/stats/components/AddDemoEmptyState'
import { AdvancedStatsTab } from '../../features/stats/components/AdvancedStatsTab'
import { MyStatsHistory } from '../../features/stats/components/MyStatsHistory'
import { PlayerLeaderboard } from '../../features/stats/components/PlayerLeaderboard'
import { TeamTrendChart } from '../../features/stats/components/TeamTrendChart'
import { useTeamTrend } from '../../features/stats/hooks/useStats'
import { GoalsCard } from '../../features/goals/components/GoalsCard'

type StatsTab = 'overview' | 'advanced'

const tabs: readonly TabItem<StatsTab>[] = [
  { id: 'overview', label: 'Przegląd' },
  { id: 'advanced', label: 'Zaawansowane' },
]

/** "Rozwój" page: team trend and leaderboard (Przegląd) plus demo-derived metrics (Zaawansowane). */
export function StatsPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const tab: StatsTab = searchParams.get('tab') === 'advanced' ? 'advanced' : 'overview'
  const { data: trend } = useTeamTrend()

  function selectTab(id: StatsTab) {
    setSearchParams(id === 'overview' ? {} : { tab: id })
  }

  return (
    <div className="flex flex-col gap-4">
      <PageHeader title="Rozwój" />
      <Tabs tabs={tabs} value={tab} onChange={selectTab} idBase="stats" />
      <div
        id="stats-panel"
        role="tabpanel"
        aria-labelledby={`stats-tab-${tab}`}
        className="flex flex-col gap-6"
      >
        {tab === 'overview' && <GoalsCard />}
        {tab === 'advanced' ? (
          <AdvancedStatsTab />
        ) : trend?.length === 0 ? (
          <AddDemoEmptyState
            title="Nie ma jeszcze żadnych meczów."
            description="Po dodaniu demki pojawią się tu trend drużyny, ranking i Twoje statystyki."
          />
        ) : (
          <>
            <TeamTrendChart />
            <PlayerLeaderboard />
            <MyStatsHistory />
          </>
        )}
      </div>
    </div>
  )
}
