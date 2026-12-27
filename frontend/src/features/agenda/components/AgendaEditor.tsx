import { useState } from 'react'
import { useUnsavedWork } from '../../../components/useUnsavedWork'
import { Button } from '../../../components/ui/Button'
import { IconButton } from '../../../components/ui/IconButton'
import type { AgendaItem, AgendaItemInput } from '../../../services/agendaApi'
import { useSetAgenda } from '../hooks/useAgenda'
import { AgendaItemAdder } from './AgendaItemAdder'

interface AgendaEditorProps {
  eventId: string
  initialItems: AgendaItem[]
  onDone: () => void
}

const toInput = ({ kind, title, targetId, roundNumber, isDone }: AgendaItemInput): AgendaItemInput => ({
  kind,
  title,
  targetId,
  roundNumber,
  isDone,
})

/** Coach/Manager editor: add, reorder and remove agenda points, saved at once. */
export function AgendaEditor({ eventId, initialItems, onDone }: AgendaEditorProps) {
  const [items, setItems] = useState(() => initialItems.map(toInput))
  const setAgenda = useSetAgenda(eventId)
  useUnsavedWork(JSON.stringify(items) !== JSON.stringify(initialItems.map(toInput)))

  const moveUp = (index: number) =>
    setItems((current) => {
      const next = [...current]
      ;[next[index - 1], next[index]] = [next[index], next[index - 1]]
      return next
    })

  return (
    <div className="flex flex-col gap-3">
      <ol className="flex flex-col gap-1">
        {items.map((item, index) => (
          <li key={index} className="flex items-center gap-2 text-sm">
            <span className="min-w-0 flex-1 break-words">
              {index + 1}. {item.title}
            </span>
            {index > 0 && <IconButton icon="arrowUp" label="Przesuń wyżej" onClick={() => moveUp(index)} />}
            <IconButton
              icon="close"
              label="Usuń punkt"
              onClick={() => setItems((current) => current.filter((_, i) => i !== index))}
            />
          </li>
        ))}
      </ol>

      <AgendaItemAdder onAdd={(item) => setItems((current) => [...current, item])} />

      {setAgenda.isError && <p className="text-sm text-danger-400">Nie udało się zapisać agendy.</p>}
      <Button
        type="button"
        isLoading={setAgenda.isPending}
        onClick={() => setAgenda.mutate(items, { onSuccess: onDone })}
      >
        Zapisz agendę
      </Button>
    </div>
  )
}
