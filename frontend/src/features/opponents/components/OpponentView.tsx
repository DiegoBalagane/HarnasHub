import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { Tabs } from '../../../components/ui/Tabs'
import type { VetoFormat } from '../../../services/opponentReportApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { ReportTabs } from '../../opponentReport/components/ReportTabs'
import { useOpponentProfile } from '../hooks/useOpponents'
import { opponentTabFrom, opponentTabs, type OpponentTab } from '../opponentTabs'
import { opponentProfilePath } from '../paths'
import { OpponentActionsMenu } from './OpponentActionsMenu'
import { MapRecords, MatchHistory, UpcomingGames } from './OpponentMatchSections'
import { OpponentNotesSection } from './OpponentNotesSection'
import { RecordBadge } from './RecordBadge'

/** One opponent: a shared header, then our history with them and the report about them as tabs (kept in the URL). */
export function OpponentView({ defaultTab }: { defaultTab: OpponentTab }) {
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const name = params.get('name') ?? ''
  const tab = opponentTabFrom(params.get('tab'), defaultTab)
  const format: VetoFormat = params.get('format') === 'Bo3' ? 'Bo3' : 'Bo1'
  const canManage = useIsCoachOrManager()
  const { data: profile, isLoading, isError } = useOpponentProfile(name)

  function setParam(key: string, value: string, replace: boolean) {
    const next = new URLSearchParams(params)
    next.set(key, value)
    setParams(next, { replace })
  }

  if (name.trim() === '') return <EmptyState icon="opponents" title="Nie wybrano przeciwnika." />

  return (
    <div className="flex w-full min-w-0 flex-col gap-4">
      <Link to="/opponents" className="inline-flex min-h-11 items-center self-start text-sm text-text-muted">
        ← Wszyscy przeciwnicy
      </Link>

      <header className="flex min-w-0 flex-wrap items-center gap-3">
        <h1 className="min-w-0 basis-full text-2xl font-bold break-words sm:basis-0 sm:grow lg:text-3xl">
          {profile?.name ?? name}
          {profile?.isHidden && <span className="ml-2 text-sm font-normal text-text-subtle">ukryty</span>}
        </h1>
        {profile && <RecordBadge wins={profile.wins} losses={profile.losses} draws={profile.draws} />}
        {profile && canManage && (
          <OpponentActionsMenu
            name={profile.name}
            isHidden={profile.isHidden}
            onRenamed={(newName) => navigate(opponentProfilePath(newName), { replace: true })}
            onGone={() => navigate('/opponents')}
          />
        )}
      </header>

      <Tabs
        tabs={opponentTabs}
        value={tab}
        idBase="opponent"
        onChange={(next) => setParam('tab', next, false)}
      />

      <div
        id="opponent-panel"
        role="tabpanel"
        aria-labelledby={`opponent-tab-${tab}`}
        className="flex min-w-0 flex-col gap-6"
      >
        {tab === 'profile' ? (
          <>
            {isLoading && <SectionLoading label="Ładowanie profilu…" />}
            {isError && <SectionError message="Nie udało się pobrać profilu przeciwnika." />}
            {profile && (
              <>
                <UpcomingGames events={profile.upcomingEvents} />
                <OpponentNotesSection
                  opponentName={profile.name}
                  notes={profile.notes}
                  canManage={canManage}
                />
                <MapRecords maps={profile.maps} />
                <MatchHistory matches={profile.matches} />
              </>
            )}
          </>
        ) : (
          <ReportTabs
            name={name}
            tab={tab}
            format={format}
            onFormatChange={(next) => setParam('format', next, true)}
          />
        )}
      </div>
    </div>
  )
}
