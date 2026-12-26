import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { Modal } from '../../components/Modal'
import { AsyncContent } from '../../components/ui/AsyncContent'
import { Card } from '../../components/ui/Card'
import { EmptyState } from '../../components/ui/EmptyState'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { MatchHeader } from '../../features/match-analysis/components/MatchHeader'
import { MatchTabs } from '../../features/match-analysis/components/MatchTabs'
import { useMatchView } from '../../features/match-analysis/hooks/useMatchView'
import { EditResultForm } from '../../features/results/components/EditResultForm'
import { useResults } from '../../features/results/hooks/useResults'
import { MatchStatsPanel } from '../../features/stats/components/MatchStatsPanel'

/** Single match page: score and round strip, then tabs — overview, rounds, players and the report. The tab, round and
 * player are kept in the URL. Reads the result from the shared results query. */
export function MatchDetailPage() {
  const { id } = useParams<{ id: string }>()
  const results = useResults()
  const canManage = useIsCoachOrManager()
  const view = useMatchView()
  const [isEditing, setIsEditing] = useState(false)
  // Handed over by the save that just happened; kept here because changing tabs drops the navigation state.
  const location = useLocation()
  const [timelineWarning] = useState(
    () => (location.state as { timelineWarning?: string | null } | null)?.timelineWarning ?? null,
  )

  return (
    <AsyncContent
      isLoading={results.isPending}
      isError={results.isLoadingError}
      errorMessage="Nie udało się pobrać meczu."
      onRetry={() => void results.refetch()}
    >
      {() => {
        const all = results.data ?? []
        const index = all.findIndex((candidate) => candidate.id === id)
        const result = all[index]

        if (!result) {
          return (
            <EmptyState
              icon="results"
              title="Nie znaleziono takiego meczu."
              action={
                <Link to="/results" className="inline-flex min-h-11 items-center text-primary-400">
                  Wróć do meczów
                </Link>
              }
            />
          )
        }

        return (
          <div className="flex w-full min-w-0 flex-col gap-5" key={result.id}>
            <MatchHeader
              result={result}
              olderId={all[index + 1]?.id}
              newerId={all[index - 1]?.id}
              canManage={canManage}
              onEdit={() => setIsEditing(true)}
              selectedRound={view.tab === 'rounds' ? view.round : null}
              onSelectRound={view.openRound}
            />

            {timelineWarning && (
              <p role="alert" className="rounded-xl bg-surface-raised p-3 text-sm text-warning-300">
                {timelineWarning}
              </p>
            )}

            {isEditing && (
              <Modal title="Edytuj wynik" onClose={() => setIsEditing(false)}>
                <EditResultForm result={result} onClose={() => setIsEditing(false)} />
              </Modal>
            )}

            <MatchTabs
              matchResultId={result.id}
              tab={view.tab}
              onTabChange={view.setTab}
              round={view.round}
              onRoundChange={view.setRound}
              overview={
                result.notes && <Card className="text-sm break-words text-text-muted">{result.notes}</Card>
              }
              players={
                <MatchStatsPanel
                  matchResultId={result.id}
                  mapName={result.mapName}
                  selectedPlayer={view.player}
                  onSelectPlayer={view.setPlayer}
                />
              }
            />
          </div>
        )
      }}
    </AsyncContent>
  )
}
