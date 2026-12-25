import { useState } from 'react'
import { YoutubeEmbed } from '../../../components/YoutubeEmbed'
import { confirmAction } from '../../../components/confirmAction'
import { useShowMore } from '../../../components/useShowMore'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Field } from '../../../components/ui/Field'
import { Select } from '../../../components/ui/Input'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import type { GrenadeType, MapName, NadeEntry } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useDeleteNade, useNades } from '../hooks/useNades'
import { grenadeTypeLabels, grenadeTypes } from '../labels'

interface NadeLibraryProps {
  /** Map picked on the Playbook page; undefined lists every map. */
  mapName?: MapName
}

/** Filterable nade library with inline YouTube previews. */
export function NadeLibrary({ mapName }: NadeLibraryProps) {
  const [type, setType] = useState<GrenadeType | ''>('')
  const { data: nades, isLoading, isError } = useNades({ mapName, type: type || undefined })
  // Each card may embed a video, so the first page is short.
  const { visible, hasMore, showMore } = useShowMore(nades, 10, `${mapName}/${type}`)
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
      <Field label="Typ granatu" className="sm:max-w-56">
        {(control) => (
          <Select
            {...control}
            value={type}
            onChange={(event) => setType(event.target.value as GrenadeType | '')}
          >
            <option value="">Wszystkie typy</option>
            {grenadeTypes.map((grenadeType) => (
              <option key={grenadeType} value={grenadeType}>
                {grenadeTypeLabels[grenadeType]}
              </option>
            ))}
          </Select>
        )}
      </Field>

      {isLoading && <SectionLoading label="Ładowanie granatów…" />}
      {isError && <SectionError message="Nie udało się pobrać granatów." />}
      {nades?.length === 0 && (
        <EmptyState
          title="Brak granatów dla tych filtrów."
          description="Dodaj pierwszy przyciskiem „+ Dodaj granat”."
        />
      )}

      <ul className="grid items-start gap-3 lg:grid-cols-2">
        {visible?.map((nade) => (
          <li key={nade.id} className="min-w-0">
            <Card>
              <div className="flex items-start justify-between gap-2">
                <div className="min-w-0">
                  <p className="font-medium break-words">{nade.title}</p>
                  <p className="text-sm text-text-muted">
                    {nade.mapName} · {grenadeTypeLabels[nade.type]}
                  </p>
                </div>
                {(canModerate || nade.createdByUserId === userId) && (
                  <Button
                    variant="ghost"
                    size="sm"
                    disabled={deleteNade.isPending}
                    onClick={() => handleDelete(nade)}
                  >
                    Usuń
                  </Button>
                )}
              </div>
              {nade.description && <p className="mt-2 text-sm text-text-muted">{nade.description}</p>}
              {nade.youtubeUrl && <YoutubeEmbed url={nade.youtubeUrl} title={nade.title} className="mt-3" />}
            </Card>
          </li>
        ))}
      </ul>

      {hasMore && (
        <Button variant="secondary" onClick={showMore}>
          Pokaż więcej
        </Button>
      )}
    </div>
  )
}
