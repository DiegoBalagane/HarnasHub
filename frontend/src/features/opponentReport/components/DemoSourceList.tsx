import { memo, useState } from 'react'
import { Link } from 'react-router-dom'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import type { OpponentDemoSource } from '../../../services/opponentDemoInsightsApi'
import type { OpponentDemo } from '../../../services/opponentDemosApi'
import { plural, sourceStatusLabels } from '../demoLabels'
import { useDeleteOpponentDemo, useSetOpponentDemoTeam } from '../hooks/useOpponentDemos'
import { OpponentDemoReplayPicker } from './OpponentDemoReplayPicker'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })
const uploadedFormatter = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'numeric' })

interface DemoSourceListProps {
  opponentName: string
  sources: OpponentDemoSource[]
  /** Uploaded demos (rosters, upload date); matched to sources by id. */
  demos: OpponentDemo[]
  canManage: boolean
}

const statusClass = (status: OpponentDemoSource['status']) =>
  status === 'Included' ? 'text-xs text-success-400' : 'text-xs text-warning-300'

/** Every demo of the opponent — our matches and uploaded files — with whether it counts. */
export const DemoSourceList = memo(function DemoSourceList({
  opponentName,
  sources,
  demos,
  canManage,
}: DemoSourceListProps) {
  const setTeam = useSetOpponentDemoTeam(opponentName)
  const remove = useDeleteOpponentDemo(opponentName)
  const [toDelete, setToDelete] = useState<string | null>(null)
  const byId = new Map(demos.map((demo) => [demo.id, demo]))

  if (sources.length === 0) {
    return <p className="text-sm text-text-muted">Brak demek tego rywala.</p>
  }

  return (
    <>
      <ul className="flex flex-col gap-2">
        {sources.map((source) => {
          const demo = byId.get(source.sourceId)

          if (source.kind === 'Match') {
            return (
              <li
                key={source.sourceId}
                className="flex flex-col gap-1 rounded-lg bg-surface-card px-3 py-2 text-sm"
              >
                <span>
                  <span className="font-medium">{source.mapName ?? 'nieznana mapa'}</span>
                  <span className="text-text-muted">
                    {' '}
                    · nasz mecz {source.ourScore}:{source.opponentScore}
                    {source.playedAtUtc && ` · ${dateFormatter.format(new Date(source.playedAtUtc))}`}
                  </span>
                </span>
                <span className={statusClass(source.status)}>
                  {sourceStatusLabels[source.status]}
                  {source.status === 'TeamUnknown' &&
                    ' — poproś graczy o połączenie konta Steam w ustawieniach'}
                </span>
                <Link
                  to={`/results/${source.sourceId}`}
                  className="inline-flex min-h-11 items-center self-start text-primary-400 hover:underline"
                >
                  Otwórz mecz
                </Link>
              </li>
            )
          }

          return (
            <li
              key={source.sourceId}
              className="flex flex-col gap-2 rounded-lg bg-surface-card px-3 py-2 text-sm"
            >
              <span>
                <span className="font-medium">{source.mapName ?? demo?.rawMapName ?? 'nieznana mapa'}</span>
                <span className="text-text-muted">
                  {' '}
                  · {source.roundsCount} {plural(source.roundsCount, 'runda', 'rundy', 'rund')}
                  {/* "wgrano <date>" already says it was uploaded. */}
                  {source.kind === 'FaceitDownload'
                    ? ' · FACEIT'
                    : (source.playedAtUtc || !demo) && ' · wgrana'}
                  {source.playedAtUtc
                    ? ` · ${dateFormatter.format(new Date(source.playedAtUtc))}`
                    : demo && ` · wgrano ${uploadedFormatter.format(new Date(demo.createdAtUtc))}`}
                </span>
              </span>
              <span className={statusClass(source.status)}>{sourceStatusLabels[source.status]}</span>
              {demo && (
                <span className="flex flex-wrap items-center gap-3">
                  <OpponentDemoReplayPicker demo={demo} opponentName={opponentName} />
                  {canManage && (
                    <button
                      type="button"
                      disabled={remove.isPending}
                      onClick={() => setToDelete(demo.id)}
                      className="min-h-11 min-w-11 text-xs text-danger-400 hover:underline disabled:opacity-50"
                    >
                      Usuń
                    </button>
                  )}
                </span>
              )}
              {canManage && demo && !demo.teamResolved && (
                <div className="grid gap-2 sm:grid-cols-2">
                  {demo.teams.map((team) => (
                    <button
                      key={team.team}
                      type="button"
                      disabled={setTeam.isPending}
                      onClick={() => setTeam.mutate({ demoId: demo.id, team: team.team })}
                      className="min-h-11 min-w-0 rounded-lg border border-surface-border px-2 py-1 text-left text-xs break-words transition hover:border-primary-500"
                    >
                      <span className="block font-medium">To rywal:</span>
                      <span className="text-text-muted">{team.names.join(', ')}</span>
                    </button>
                  ))}
                </div>
              )}
            </li>
          )
        })}
      </ul>
      {(setTeam.isError || remove.isError) && (
        <p className="text-sm text-danger-400">{(setTeam.error ?? remove.error)?.message}</p>
      )}
      {toDelete && (
        <ConfirmDialog
          title="Usunąć demkę?"
          message="Zniknie analiza tej demki i jej powtórki. Tej operacji nie można cofnąć."
          confirmLabel="Usuń demkę"
          isConfirming={remove.isPending}
          onConfirm={() => remove.mutate(toDelete, { onSettled: () => setToDelete(null) })}
          onCancel={() => setToDelete(null)}
        />
      )}
    </>
  )
})
