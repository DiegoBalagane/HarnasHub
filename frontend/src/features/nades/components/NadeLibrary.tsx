import { useState } from 'react'
import { confirmAction } from '../../../components/confirmAction'
import { useShowMore } from '../../../components/useShowMore'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Sheet } from '../../../components/ui/Sheet'
import { NadeMedia } from './NadeMedia'
import { NadeSkillBar } from './NadeSkillBar'
import type { NadeEntry } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useDeleteNade } from '../hooks/useNades'
import { grenadeTypeLabels, nadeSideLabel } from '../labels'
import { EditNadeForm } from './EditNadeForm'
import { NadeVideoActions } from './NadeVideoActions'

interface NadeLibraryProps {
  /** Entries already narrowed by the filters. */
  nades: NadeEntry[]
  /** Changes with the filters and goes back to the first page. */
  resetKey: string
}

/** Grenade cards with inline video previews and the author's actions. */
export function NadeLibrary({ nades, resetKey }: NadeLibraryProps) {
  // Each card may embed a video, so the first page is short.
  const { visible, hasMore, showMore } = useShowMore(nades, 10, resetKey)
  const [editing, setEditing] = useState<NadeEntry | null>(null)
  const userId = useAuthStore((state) => state.userId)
  const deleteNade = useDeleteNade()
  const canModerate = useIsCoachOrManager()

  async function handleDelete(nade: NadeEntry) {
    const confirmed = await confirmAction({
      title: 'Usunąć granat?',
      message: `„${nade.title}” zniknie na stałe.`,
    })
    if (confirmed) deleteNade.mutate(nade.id)
  }

  return (
    <div className="flex w-full flex-col gap-4">
      <ul className="grid gap-3 lg:grid-cols-2">
        {visible?.map((nade) => (
          <li key={nade.id} className="min-w-0">
            {/* Cards of one row share the height, with the actions lined up at the bottom. */}
            <Card className="flex h-full flex-col">
              <div className="min-w-0">
                <p className="font-medium break-words">{nade.title}</p>
                <p className="text-sm text-text-muted">
                  {nade.mapName} · {grenadeTypeLabels[nade.type]} · {nadeSideLabel(nade.side)}
                </p>
              </div>
              {nade.description && <p className="mt-2 text-sm text-text-muted">{nade.description}</p>}
              <NadeMedia nade={nade} className="mt-3" />
              <NadeSkillBar nadeId={nade.id} />
              {(canModerate || nade.createdByUserId === userId) && (
                <div className="mt-auto flex flex-wrap justify-end gap-2 pt-3">
                  <NadeVideoActions nade={nade} />
                  <Button variant="ghost" size="sm" onClick={() => setEditing(nade)}>
                    Edytuj
                  </Button>
                  <Button
                    variant="ghost"
                    size="sm"
                    disabled={deleteNade.isPending}
                    onClick={() => handleDelete(nade)}
                  >
                    Usuń
                  </Button>
                </div>
              )}
            </Card>
          </li>
        ))}
      </ul>

      {hasMore && (
        <Button variant="secondary" onClick={showMore}>
          Pokaż więcej
        </Button>
      )}

      {editing && (
        <Sheet title="Edytuj granat" onClose={() => setEditing(null)}>
          <EditNadeForm nade={editing} onDone={() => setEditing(null)} />
        </Sheet>
      )}
    </div>
  )
}
