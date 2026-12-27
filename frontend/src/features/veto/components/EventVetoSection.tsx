import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Modal } from '../../../components/Modal'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { opponentReportPath } from '../../opponents/paths'
import { useEventVeto } from '../hooks/useVeto'
import { vetoActionClasses, vetoActionLabels, vetoActorLabels } from '../labels'
import { EventVetoEditor } from './EventVetoEditor'
import { FaceitRoomLink } from './FaceitRoomLink'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

interface EventVetoSectionProps {
  eventId: string
  opponent: string
}

/** The veto of a match-like event shown as a row of chips, with a Coach/Manager button to record or edit it. */
export function EventVetoSection({ eventId, opponent }: EventVetoSectionProps) {
  const canManage = useIsCoachOrManager()
  const [isEditing, setIsEditing] = useState(false)
  const { data: steps, isLoading, isError } = useEventVeto(eventId)

  return (
    <div className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-raised p-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="text-sm font-medium">Veto</h3>
        <div className="flex items-center gap-3 text-xs">
          <Link
            to={`${opponentReportPath(opponent)}&tab=maps`}
            className="inline-flex min-h-11 items-center text-primary-400 hover:underline"
          >
            Sugestia asystenta →
          </Link>
          {canManage && steps && (
            <button
              type="button"
              onClick={() => setIsEditing(true)}
              className="min-h-11 text-text-muted hover:text-text"
            >
              {steps.length === 0 ? 'Zapisz veto' : 'Edytuj veto'}
            </button>
          )}
        </div>
      </div>

      {canManage && <FaceitRoomLink eventId={eventId} opponent={opponent} />}

      {isLoading && <SectionLoading label="Ładowanie veto…" compact />}
      {isError && <SectionError message="Nie udało się pobrać veto." compact />}
      {steps?.length === 0 && <p className="text-xs text-text-subtle">Veto nie zostało jeszcze zapisane.</p>}

      {steps && steps.length > 0 && (
        <ol className="flex flex-wrap gap-1.5">
          {steps.map((step) => (
            <li
              key={step.order}
              className={`rounded-full border px-2 py-0.5 text-xs ${vetoActionClasses[step.action]}`}
            >
              {step.order}. {vetoActorLabels[step.actor]} {vetoActionLabels[step.action]} {step.mapName}
            </li>
          ))}
        </ol>
      )}

      {isEditing && steps && (
        <Modal title={`Veto vs ${opponent}`} onClose={() => setIsEditing(false)}>
          <EventVetoEditor eventId={eventId} initialSteps={steps} onDone={() => setIsEditing(false)} />
        </Modal>
      )}
    </div>
  )
}
