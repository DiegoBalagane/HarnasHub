import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Modal } from '../../../components/Modal'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { mapSideLabels } from '../../map-strategy/labels'
import { ReadReceiptBar } from '../../read-receipts/components/ReadReceiptBar'
import { economyLabels } from '../../tactics/labels'
import { useGamePlan } from '../hooks/useGamePlan'
import { GamePlanEditor } from './GamePlanEditor'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { Icon } from '../../../components/ui/Icon'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })

/** An event's game plan for the whole team: notes plus links straight into the attached tactics and boards. */
export function GamePlanSection({ eventId, title }: { eventId: string; title: string }) {
  const canManage = useIsCoachOrManager()
  const [isEditing, setIsEditing] = useState(false)
  const { data: plan, isLoading, isError } = useGamePlan(eventId)
  const isEmpty = plan && !plan.notes && plan.tactics.length === 0 && plan.boards.length === 0

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-raised p-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="text-sm font-medium">Plan</h3>
        {canManage && plan && (
          <Button variant="ghost" type="button" onClick={() => setIsEditing(true)}>
            {isEmpty ? 'Przygotuj plan' : 'Edytuj plan'}
          </Button>
        )}
      </div>

      {isLoading && <SectionLoading label="Ładowanie planu…" compact />}
      {isError && <SectionError message="Nie udało się pobrać planu." compact />}
      {isEmpty && <p className="text-xs text-text-subtle">Plan nie został jeszcze przygotowany.</p>}

      {plan && !isEmpty && (
        <>
          {plan.notes && <p className="whitespace-pre-wrap text-sm text-text-muted">{plan.notes}</p>}

          {plan.tactics.length > 0 && (
            <ul className="flex flex-col gap-1 text-sm">
              {plan.tactics.map((tactic) => (
                <li key={tactic.id}>
                  <Link
                    to={`/playbook?tab=tactics&map=${tactic.mapName}&tactic=${tactic.id}`}
                    className="inline-flex min-h-11 items-center gap-1 hover:underline"
                  >
                    <Icon name="map" className="inline h-4 w-4 align-text-bottom" /> {tactic.name}
                  </Link>
                  <span className="text-xs text-text-subtle">
                    {' '}
                    · {tactic.mapName} · {mapSideLabels[tactic.side]} · {economyLabels[tactic.economy]}
                  </span>
                </li>
              ))}
            </ul>
          )}

          {plan.boards.length > 0 && (
            <ul className="flex flex-col gap-1 text-sm">
              {plan.boards.map((board) => (
                <li key={board.id}>
                  <Link to={`/playbook?tab=boards&board=${board.id}`} className="hover:underline">
                    <Icon name="edit" className="inline h-4 w-4 align-text-bottom" /> {board.title}
                  </Link>
                  <span className="text-xs text-text-subtle"> · {board.mapName}</span>
                </li>
              ))}
            </ul>
          )}

          <ReadReceiptBar kind="GamePlan" targetId={eventId} />

          {plan.updatedAtUtc && (
            <p className="text-xs text-text-subtle">
              Zaktualizowano {dateFormatter.format(new Date(plan.updatedAtUtc))}
            </p>
          )}
        </>
      )}

      {isEditing && plan && (
        <Modal title={`Plan — ${title}`} onClose={() => setIsEditing(false)} wide>
          <GamePlanEditor plan={plan} onDone={() => setIsEditing(false)} />
        </Modal>
      )}
    </div>
  )
}
