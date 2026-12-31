import { type ReactNode } from 'react'
import { Card } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { Tabs, type TabItem } from '../../../components/ui/Tabs'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { MatchRecordings } from '../../voice/components/MatchRecordings'
import { useVoiceRecordings, useVoiceStatus } from '../../voice/hooks/useVoice'
import { timelinePlayers } from '../demoPlayers'
import { isMissingTimeline, useMatchTimeline } from '../hooks/useMatchAnalysis'
import type { MatchTab } from '../matchUrl'
import { AttachDemoButton } from './AttachDemoButton'
import { AttachDemoNotice } from './AttachDemoNotice'
import { ExcludedPlayersBar } from './ExcludedPlayersBar'
import { KeyMomentsPanel } from './KeyMomentsPanel'
import { MatchDeepAnalysisPanel } from './MatchDeepAnalysisPanel'
import { MatchInsightsPanel } from './MatchInsightsPanel'
import { MatchPlayerAnalysis } from './MatchPlayerAnalysis'
import { MatchSummaryPanel } from './MatchSummaryPanel'
import { PlayerTrendsPanel } from './PlayerTrendsPanel'
import { RoundTimeline } from './RoundTimeline'
import { UnrecognizedPlayers } from './UnrecognizedPlayers'

const matchTabs: readonly TabItem<MatchTab>[] = [
  { id: 'overview', label: 'Przegląd' },
  { id: 'rounds', label: 'Rundy' },
  { id: 'players', label: 'Gracze' },
  { id: 'ai', label: 'Raport trenera' },
  { id: 'voice', label: 'Nagrania' },
]

interface MatchTabsProps {
  matchResultId: string
  tab: MatchTab
  onTabChange: (tab: MatchTab) => void
  round: number | null
  onRoundChange: (round: number | null) => void
  /** Rendered at the top of the overview tab (notes…). */
  overview?: ReactNode
  /** The per-player stats panel shown on the players tab. */
  players: ReactNode
}

/** Match page body: the tabs, and from 1024px the key findings pinned beside all but the report tab, which has its own,
 * and the recordings, which need the width. */
export function MatchTabs({
  matchResultId,
  tab,
  onTabChange,
  round,
  onRoundChange,
  overview,
  players,
}: MatchTabsProps) {
  const canManage = useIsCoachOrManager()
  const { data: timeline, isLoading, error } = useMatchTimeline(matchResultId)
  const missing = isMissingTimeline(error)
  // Shown once, in the tab itself — the side insights would only repeat the same message.
  const failed = error !== null && !missing
  // No empty tab: recordings show up where the bot is set up, or where this match already has some.
  const voiceStatus = useVoiceStatus()
  const recordings = useVoiceRecordings(matchResultId)
  const hasVoice = voiceStatus.data?.isConfigured === true || (recordings.data?.length ?? 0) > 0
  const tabs = matchTabs.filter(
    (item) => (item.id !== 'ai' || canManage) && (item.id !== 'voice' || hasVoice),
  )
  const active = tabs.some((item) => item.id === tab) ? tab : 'overview'
  const isWide = active === 'ai' || active === 'voice'

  const noTimeline = (
    <Card className="flex flex-col items-start gap-3 text-sm text-text-muted">
      <p>{error?.message}</p>
      <p>
        Rundy, ekonomia i wnioski pojawią się po dołączeniu demki.
        {!canManage && ' Dołącza ją trener lub manager.'}
      </p>
      {canManage && <AttachDemoButton matchResultId={matchResultId} />}
    </Card>
  )

  return (
    <div className="flex min-w-0 flex-col gap-4">
      <Tabs tabs={tabs} value={active} onChange={onTabChange} idBase="match" />
      {canManage && <AttachDemoNotice key={matchResultId} matchResultId={matchResultId} />}

      <div className="grid min-w-0 items-start gap-4 lg:grid-cols-12">
        <div
          id="match-panel"
          role="tabpanel"
          aria-labelledby={`match-tab-${active}`}
          className={`flex min-w-0 flex-col gap-4 ${isWide ? 'lg:col-span-12' : 'lg:col-span-8'}`}
        >
          {active === 'overview' && (
            <>
              {overview}
              {failed && <SectionError message={error.message} />}
              {timeline && !timeline.ourTeamResolved && (
                <UnrecognizedPlayers
                  players={timelinePlayers(timeline)}
                  savedNote="Zapisano. Podmień demkę, żeby rozpoznała naszą drużynę."
                />
              )}
              {!canManage && !missing && (
                <KeyMomentsPanel key={matchResultId} matchResultId={matchResultId} />
              )}
              {missing ? noTimeline : <MatchDeepAnalysisPanel matchResultId={matchResultId} />}
            </>
          )}

          {active === 'rounds' && (
            <>
              {isLoading && <SectionLoading label="Ładowanie osi czasu…" />}
              {missing && noTimeline}
              {failed && <SectionError message={error.message} />}
              {timeline && (
                <RoundTimeline
                  matchResultId={matchResultId}
                  timeline={timeline}
                  selectedRound={round}
                  onSelectRound={onRoundChange}
                />
              )}
              {timeline && canManage && (
                <AttachDemoButton matchResultId={matchResultId} label="Podmień demkę" />
              )}
            </>
          )}

          {active === 'players' && (
            <div className="flex min-w-0 flex-col gap-6">
              {players}
              {!missing && <ExcludedPlayersBar matchResultId={matchResultId} />}
              {!missing && <MatchPlayerAnalysis matchResultId={matchResultId} />}
            </div>
          )}

          {active === 'voice' && <MatchRecordings matchResultId={matchResultId} />}

          {active === 'ai' &&
            (missing ? (
              noTimeline
            ) : (
              <>
                <KeyMomentsPanel key={`moments-${matchResultId}`} matchResultId={matchResultId} />
                <MatchSummaryPanel key={matchResultId} matchResultId={matchResultId} />
                <PlayerTrendsPanel matchResultId={matchResultId} />
              </>
            ))}
        </div>

        {!missing && !failed && !isWide && (
          <aside
            className={`min-w-0 lg:sticky lg:top-4 lg:col-span-4 lg:block lg:max-h-[calc(100dvh-2rem)] lg:overflow-y-auto ${
              active === 'overview' ? '-order-1 lg:order-none' : 'hidden'
            }`}
          >
            <MatchInsightsPanel matchResultId={matchResultId} />
          </aside>
        )}
      </div>
    </div>
  )
}
