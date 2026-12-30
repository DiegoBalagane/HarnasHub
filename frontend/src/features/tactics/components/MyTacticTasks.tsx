import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { MapName } from '../../../services/nadesApi'
import type { MyTacticTask } from '../../../services/tacticsApi'
import { mapSideLabels } from '../../map-strategy/labels'
import { useMyTacticTasks } from '../hooks/useTactics'
import { formatRoundTime } from './import/demoImport'

interface MyTacticTasksProps {
  mapName?: MapName
  /** `step` counts from 1; null for the tactic as a whole. */
  onSelect: (tacticId: string, step: number | null) => void
}

const kindLabels = { Throw: 'Rzut', Position: 'Ustawienie', Point: 'Notatka' }

/** "Grasz: Wejście", "Rzut · moment 3 (Wejście na A) · 0:48". */
function taskHeading(task: MyTacticTask): string {
  if (task.kind === 'Player') return `Grasz: ${task.playerLabel}`
  const time = task.second === null ? '' : ` · ${formatRoundTime(task.second)}`
  return `${kindLabels[task.kind]} · moment ${task.stepNumber} (${task.stepTitle})${time}`
}

/** "Moja rola" in tactics: everything that is yours or your role's, grouped by tactic; each row opens the tactic at
 * its moment. */
export function MyTacticTasks({ mapName, onSelect }: MyTacticTasksProps) {
  const { data: tasks, isPending, isError } = useMyTacticTasks(mapName)

  if (isPending) return <SectionLoading label="Ładowanie Twojej roli…" />
  if (isError) return <SectionError message="Nie udało się pobrać Twojej roli." />
  if (tasks.length === 0) {
    return (
      <EmptyState
        title="Nie masz jeszcze przypisanej roli w taktykach."
        description="Role przypisuje trener lub manager w edytorze taktyki."
      />
    )
  }

  // The server sends them in order: by tactic, the role first, then by moment.
  const tactics = new Map<string, MyTacticTask[]>()
  for (const task of tasks) tactics.set(task.tacticId, [...(tactics.get(task.tacticId) ?? []), task])

  return (
    <ul className="flex w-full max-w-2xl flex-col gap-3">
      {[...tactics].map(([tacticId, rows]) => (
        <li key={tacticId} className="rounded-xl bg-surface-card p-3">
          <h3 className="font-medium break-words">{rows[0].tacticName}</h3>
          <p className="text-xs text-text-muted">
            {rows[0].mapName} · {mapSideLabels[rows[0].side]}
          </p>
          <ul className="mt-1 flex flex-col">
            {rows.map((task, index) => (
              // The list is read-only and replaced as a whole, and two tasks can look the same.
              <li key={index}>
                <button
                  type="button"
                  onClick={() => onSelect(tacticId, task.stepNumber)}
                  className="flex min-h-11 w-full flex-col justify-center rounded-lg px-2 py-1 text-left hover:bg-surface-raised"
                >
                  <span className={`text-sm break-words ${task.kind === 'Player' ? 'font-medium' : ''}`}>
                    {taskHeading(task)}
                  </span>
                  {task.description && (
                    <span className="text-sm break-words text-text-muted">{task.description}</span>
                  )}
                  {task.nadeTitle && (
                    <span className="text-xs text-text-subtle">Granat: {task.nadeTitle}</span>
                  )}
                </button>
              </li>
            ))}
          </ul>
        </li>
      ))}
    </ul>
  )
}
