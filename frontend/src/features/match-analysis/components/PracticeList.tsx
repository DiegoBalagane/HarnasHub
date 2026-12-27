import { memo, useState } from 'react'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import type { PracticeItem } from '../../../services/matchSummaryApi'
import { AssignTaskForm } from '../../tasks/components/AssignTaskForm'
import { RoundButtons } from './RoundButtons'

/** What a task made from a practice item says: the exercise and where in the match it comes from. */
function taskDescription(item: PracticeItem): string {
  const rounds = item.rounds.length > 0 ? ` (rundy: ${item.rounds.join(', ')})` : ''
  return `${item.exercise}\nZ meczu: ${item.insightTitle}${rounds}`
}

/** The numbered exercises of the summary (Coach/Manager), each with its source and a button that makes it a task. */
export const PracticeList = memo(function PracticeList({
  items,
  onOpenRound,
}: {
  items: PracticeItem[]
  onOpenRound: (roundNumber: number, title: string) => void
}) {
  const [taskItem, setTaskItem] = useState<PracticeItem | null>(null)

  if (items.length === 0) {
    return <p className="text-sm text-text-muted">Brak pilnych rzeczy do przećwiczenia po tym meczu.</p>
  }

  return (
    <>
      <ol className="flex list-decimal flex-col gap-3 pl-5">
        {items.map((item) => (
          <li key={item.code} className="min-w-0 break-words">
            <p className="font-medium">{item.title}</p>
            <p className="text-sm">{item.exercise}</p>
            <p className="mt-1 text-xs text-text-muted">Z meczu: {item.insightTitle}</p>
            <RoundButtons
              rounds={item.rounds}
              onOpenRound={(round) => onOpenRound(round, item.insightTitle)}
            />
            <Button variant="ghost" size="sm" onClick={() => setTaskItem(item)}>
              Zrób z tego zadanie
            </Button>
          </li>
        ))}
      </ol>
      {taskItem && (
        <Modal title="Przydziel zadanie" onClose={() => setTaskItem(null)}>
          <AssignTaskForm
            initialTitle={taskItem.title}
            initialDescription={taskDescription(taskItem)}
            onDone={() => setTaskItem(null)}
          />
        </Modal>
      )}
    </>
  )
})
