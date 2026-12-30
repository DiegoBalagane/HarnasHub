import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { MapName } from '../../../services/nadesApi'
import type { MyTacticTask } from '../../../services/tacticsApi'
import { mapSideLabels } from '../../map-strategy/labels'
import { useMyTacticTasks } from '../hooks/useTactics'
import { formatRoundTime } from './import/demoImport'

interface MyTacticTasksProps {
  mapName?: MapName
  onSelect: (tacticId: string) => void
}

/** "Grasz: Wejście", "Rzut · moment 3 (Wejście na A) · 0:48". */
function taskHeading(task: MyTacticTask): string {
  if (task.kind === 'Player') return `Grasz: ${task.playerLabel}`
  const kind = { Throw: 'Rzut', Position: 'Ustawienie', Point: 'Notatka' }[task.kind]
  const time = task.second === null ? '' : ` · ${formatRoundTime(task.second)}`
  return `${kind} · moment ${task.stepNumber} (${task.stepTitle})${time}`
}

/** "Moje zadania w taktykach": everything that is yours or your role's, with its tactic one tap away. */
export function MyTacticTasks({ mapName, onSelect }: MyTacticTasksProps) {
  const { data: tasks, isPending, isError } = useMyTacticTasks(mapName)

  if (isPending) return <SectionLoading label="Ładowanie Twoich zadań…" />
  if (isError) return <SectionError message="Nie udało się pobrać Twoich zadań." />
  if (tasks.length === 0) {
    return (
      <EmptyState
        title="Nie masz jeszcze zadań w taktykach."
        description="Trener przypisuje je w edytorze taktyki."
      />
    )
  }

  return (
    <ul className="flex w-full max-w-2xl flex-col gap-2">
      {tasks.map((task, index) => (
        // The list is read-only and replaced as a whole, and two tasks can look the same.
        <li key={`${task.tacticId}-${index}`}>
          <button
            type="button"
            onClick={() => onSelect(task.tacticId)}
            className="flex w-full flex-col rounded-xl bg-surface-card p-3 text-left hover:bg-surface-raised"
          >
            <span className="font-medium break-words">{task.tacticName}</span>
            <span className="text-xs text-text-muted">
              {task.mapName} · {mapSideLabels[task.side]}
            </span>
            <span className="text-sm break-words">{taskHeading(task)}</span>
            {task.description && <span className="text-sm break-words">{task.description}</span>}
            {task.nadeTitle && <span className="text-xs text-text-muted">Granat: {task.nadeTitle}</span>}
          </button>
        </li>
      ))}
    </ul>
  )
}
