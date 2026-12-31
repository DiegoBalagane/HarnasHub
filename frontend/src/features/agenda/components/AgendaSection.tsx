import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { Checkbox } from '../../../components/ui/Toggle'
import type { AgendaItem } from '../../../services/agendaApi'
import type { NadeEntry } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useNades } from '../../nades/hooks/useNades'
import { useAgenda, useSetAgendaItemDone } from '../hooks/useAgenda'
import { AgendaEditor } from './AgendaEditor'

/** Where a point leads; free text has nowhere to go. */
function itemPath({ kind, targetId, title }: AgendaItem, nades: NadeEntry[] | undefined): string | null {
  if (!targetId) return null
  if (kind === 'Tactic') return `/playbook?tab=tactics&tactic=${targetId}`
  if (kind === 'Nade') {
    // The point may be worded differently than the grenade, and the library is searched by the grenade's own title.
    const query = nades?.find((nade) => nade.id === targetId)?.title ?? title
    return `/playbook?${new URLSearchParams({ tab: 'nades', q: query })}`
  }
  return `/results/${targetId}?tab=rounds`
}

/** The plan of a training: points the staff tick off as the session goes. */
export function AgendaSection({ eventId, title }: { eventId: string; title: string }) {
  const canManage = useIsCoachOrManager()
  const [isEditing, setIsEditing] = useState(false)
  const { data: items, isLoading, isError } = useAgenda(eventId)
  const setDone = useSetAgendaItemDone(eventId)
  const { data: nades } = useNades({}, items?.some((item) => item.kind === 'Nade') ?? false)

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-raised p-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="text-sm font-medium">
          Agenda
          {items && items.length > 0 ? ` (${items.filter((i) => i.isDone).length}/${items.length})` : ''}
        </h3>
        {canManage && items && (
          <Button variant="ghost" type="button" onClick={() => setIsEditing(true)}>
            {items.length === 0 ? 'Ułóż agendę' : 'Edytuj agendę'}
          </Button>
        )}
      </div>

      {isLoading && <SectionLoading label="Ładowanie agendy…" compact />}
      {isError && <SectionError message="Nie udało się pobrać agendy." compact />}
      {items?.length === 0 && <p className="text-xs text-text-subtle">Agenda nie została jeszcze ułożona.</p>}

      {items && items.length > 0 && (
        <ol className="flex flex-col gap-1 text-sm">
          {items.map((item) => {
            const path = itemPath(item, nades)
            return (
              <li key={item.id} className="flex items-center justify-between gap-2">
                {canManage ? (
                  <Checkbox
                    label={item.title}
                    checked={item.isDone}
                    onChange={() => setDone.mutate({ itemId: item.id, isDone: !item.isDone })}
                  />
                ) : (
                  <span
                    className={`min-h-11 content-center break-words ${item.isDone ? 'line-through' : ''}`}
                  >
                    {item.title}
                  </span>
                )}
                {path && (
                  <Link to={path} className="inline-flex min-h-11 shrink-0 items-center underline">
                    Otwórz
                  </Link>
                )}
              </li>
            )
          })}
        </ol>
      )}
      {setDone.isError && <p className="text-sm text-danger-400">Nie udało się zapisać.</p>}

      {isEditing && items && (
        <Modal title={`Agenda — ${title}`} onClose={() => setIsEditing(false)}>
          <AgendaEditor eventId={eventId} initialItems={items} onDone={() => setIsEditing(false)} />
        </Modal>
      )}
    </div>
  )
}
