import { Link } from 'react-router-dom'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useMapPositions } from '../../map-strategy/hooks/useMapStrategy'
import { useMyTacticTasks } from '../../tactics/hooks/useTactics'
import { economyLabels } from '../../tactics/labels'
import { groupByEconomy, myNades } from '../myMapTasks'
import { MyMapNades } from './MyMapNades'

interface MyMapTasksProps {
  mapName: MapName
  side: MapSide
}

/** "Twoje zadania": where I stand, what I play in each tactic of this side and which grenades I need for it. */
export function MyMapTasks({ mapName, side }: MyMapTasksProps) {
  const userId = useAuthStore((state) => state.userId)
  const canManage = useIsCoachOrManager()
  const positions = useMapPositions(mapName)
  const tasks = useMyTacticTasks(mapName)

  if (positions.isError || tasks.isError) return <SectionError message="Nie udało się pobrać Twoich zadań." />
  if (!positions.data || !tasks.data) return <SectionLoading label="Ładowanie Twoich zadań…" />

  const position = positions.data.find((candidate) => candidate.userId === userId && candidate.side === side)
  const groups = groupByEconomy(tasks.data, side)
  const nades = myNades(tasks.data, side)

  if (!position && groups.length === 0) {
    // The staff plan for others, so having nothing of their own needs no explanation.
    return canManage ? null : (
      <p className="text-sm text-text-muted">Trener nie przypisał Ci jeszcze zadań na tej stronie.</p>
    )
  }

  return (
    <section aria-labelledby="my-map-tasks" className="flex w-full max-w-2xl flex-col gap-3">
      <h2 id="my-map-tasks" className="font-semibold">
        Twoje zadania
      </h2>

      {position && (
        <div className="rounded-xl bg-surface-card px-3 py-2">
          <p className="text-xs text-text-subtle">Twoja pozycja</p>
          {position.label && <p className="font-medium break-words">{position.label}</p>}
          {position.note && <p className="text-sm break-words whitespace-pre-wrap">{position.note}</p>}
          {!position.label && !position.note && (
            <p className="text-sm">Twoje miejsce pokazuje pinezka „TY” na radarze niżej.</p>
          )}
        </div>
      )}

      {groups.map((group) => (
        <div key={group.economy} className="flex flex-col gap-1">
          <h3 className="text-sm font-medium text-text-muted">{economyLabels[group.economy]}</h3>
          <ul aria-label={`Taktyki: ${economyLabels[group.economy]}`} className="flex flex-col gap-1">
            {group.rows.map((row) => (
              <li key={row.tacticId}>
                <Link
                  to={`/playbook?${new URLSearchParams({ tab: 'tactics', map: mapName, tactic: row.tacticId })}`}
                  className="flex min-h-11 flex-col justify-center rounded-xl bg-surface-card px-3 py-2 hover:bg-surface-raised"
                >
                  <span className="text-sm break-words">
                    <span className="font-medium">{row.tacticName}</span>
                    {row.playerLabel && <span> · Grasz: {row.playerLabel}</span>}
                  </span>
                  {row.description && (
                    <span className="text-sm break-words text-text-muted">{row.description}</span>
                  )}
                </Link>
              </li>
            ))}
          </ul>
        </div>
      ))}

      {nades.length > 0 && <MyMapNades mapName={mapName} nades={nades} />}
    </section>
  )
}
