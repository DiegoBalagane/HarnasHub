import { useState } from 'react'
import { YoutubeEmbed } from '../../../components/YoutubeEmbed'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import type { GrenadeType, MapName } from '../../../services/nadesApi'
import { useDeleteNade, useNades } from '../hooks/useNades'
import { grenadeTypeLabels, mapNames } from '../labels'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

const grenadeTypes: GrenadeType[] = ['Smoke', 'Flash', 'Molotov', 'Frag']
const coachRoles = new Set(['Coach', 'Manager'])

interface NadeLibraryProps {
  /** Map chosen by the host page (Playbook); when set, the built-in map selector is hidden. */
  mapName?: MapName
}

/** Filterable per-map nade library with inline YouTube previews. */
export function NadeLibrary({ mapName: controlledMapName }: NadeLibraryProps) {
  const [ownMapName, setMapName] = useState<MapName | ''>('')
  const mapName = controlledMapName ?? ownMapName
  const [type, setType] = useState<GrenadeType | ''>('')
  const {
    data: nades,
    isLoading,
    isError,
  } = useNades({ mapName: mapName || undefined, type: type || undefined })
  const { userId, role } = useAuthStore()
  const deleteNade = useDeleteNade()
  const canModerate = role !== null && coachRoles.has(role)

  return (
    <div className="flex w-full flex-col gap-4">
      <div className="flex gap-3">
        {controlledMapName === undefined && (
          <select
            value={mapName}
            onChange={(event) => setMapName(event.target.value as MapName | '')}
            className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
          >
            <option value="">Wszystkie mapy</option>
            {mapNames.map((map) => (
              <option key={map} value={map}>
                {map}
              </option>
            ))}
          </select>
        )}

        <select
          value={type}
          onChange={(event) => setType(event.target.value as GrenadeType | '')}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        >
          <option value="">Wszystkie typy</option>
          {grenadeTypes.map((grenadeType) => (
            <option key={grenadeType} value={grenadeType}>
              {grenadeTypeLabels[grenadeType]}
            </option>
          ))}
        </select>
      </div>

      {isLoading && <SectionLoading label="Ładowanie…" />}
      {isError && <SectionError message="Nie udało się pobrać granatów." />}
      {nades?.length === 0 && (
        <p className="text-text-muted">
          Brak granatów dla tych filtrów — dodaj pierwszy przyciskiem „+ Dodaj granat”.
        </p>
      )}

      <ul className="flex flex-col gap-3">
        {nades?.map((nade) => {
          const canDelete = canModerate || nade.createdByUserId === userId

          return (
            <li key={nade.id} className="rounded-md border border-surface-border p-4">
              <div className="flex items-start justify-between">
                <div>
                  <p className="font-medium">{nade.title}</p>
                  <p className="text-sm text-text-muted">
                    {nade.mapName} · {grenadeTypeLabels[nade.type]}
                  </p>
                </div>
                {canDelete && (
                  <button
                    onClick={() => deleteNade.mutate(nade.id)}
                    disabled={deleteNade.isPending}
                    className="min-w-11 text-xs text-text-subtle hover:text-danger-400"
                  >
                    Usuń
                  </button>
                )}
              </div>

              {nade.description && <p className="mt-2 text-sm text-text-muted">{nade.description}</p>}

              {nade.youtubeUrl && <YoutubeEmbed url={nade.youtubeUrl} title={nade.title} className="mt-3" />}
            </li>
          )
        })}
      </ul>
    </div>
  )
}
