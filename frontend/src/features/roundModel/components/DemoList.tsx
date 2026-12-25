import { useState, type FormEvent } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { useShowMore } from '../../../components/useShowMore'
import { MODEL_PANEL } from '../../../constants'
import type { TrainingDemo, TrainingDemos } from '../../../services/modelApi'
import { useDeleteDemo, useUpdateDemo } from '../hooks/useRoundModel'
import { dateToUtc, formatDate } from '../labels'

const demoName = (demo: TrainingDemo) => demo.mapName ?? demo.rawMapName ?? 'nieznana mapa'

/** Inline form correcting one demo's date and source. */
function EditDemo({ demo, onClose }: { demo: TrainingDemo; onClose: () => void }) {
  const update = useUpdateDemo()
  const [day, setDay] = useState(demo.playedAtUtc.slice(0, 10))
  const [source, setSource] = useState(demo.source)

  function save(event: FormEvent) {
    event.preventDefault()
    update.mutate({ id: demo.id, playedAtUtc: dateToUtc(day), source: source.trim() }, { onSuccess: onClose })
  }

  return (
    <form onSubmit={save} className="flex flex-col gap-2 py-2">
      <div className="grid gap-2 sm:grid-cols-2">
        <Field label="Data meczu">
          {(control) => (
            <Input {...control} type="date" required value={day} onChange={(e) => setDay(e.target.value)} />
          )}
        </Field>
        <Field label="Źródło">
          {(control) => (
            <Input
              {...control}
              required
              maxLength={100}
              value={source}
              onChange={(e) => setSource(e.target.value)}
            />
          )}
        </Field>
      </div>
      {update.isError && (
        <p role="alert" className="text-sm text-danger-400">
          {update.error.message}
        </p>
      )}
      <div className="flex gap-2">
        <Button type="submit" size="sm" isLoading={update.isPending} disabled={!source.trim()}>
          Zapisz
        </Button>
        <Button variant="secondary" size="sm" onClick={onClose}>
          Anuluj
        </Button>
      </div>
    </form>
  )
}

/** Per-map counters and the analysed demos, with date/source correction and removal. */
export function DemoList({ data }: { data: TrainingDemos }) {
  const remove = useDeleteDemo()
  const [editing, setEditing] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<TrainingDemo | null>(null)
  const { visible, hasMore, showMore } = useShowMore(data.demos, MODEL_PANEL.demosPageSize)

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Demki w bazie: {data.demos.length}</h2>
      <ul className="grid grid-cols-2 gap-2 sm:grid-cols-4" aria-label="Demki na mapę">
        {data.maps.map(({ map, demos }) => (
          <li key={map} className="rounded-lg bg-surface-raised px-3 py-2 text-sm">
            <span className="text-text">
              {map} {demos} z {data.recommendedDemosPerMap}
            </span>
            <div className="mt-1 h-1 rounded bg-surface-card" aria-hidden="true">
              <div
                className="h-1 rounded bg-primary-500"
                style={{ width: `${Math.min(100, (demos / data.recommendedDemosPerMap) * 100)}%` }}
              />
            </div>
          </li>
        ))}
      </ul>

      {data.demos.length === 0 ? (
        <EmptyState
          title="Nie ma jeszcze żadnej demki."
          description="Wgraj demki pro powyżej. Lista pokazuje tylko te, których analiza się udała."
        />
      ) : (
        <ul className="flex flex-col divide-y divide-surface-raised">
          {visible?.map((demo) => (
            <li key={demo.id} className="py-1">
              {editing === demo.id ? (
                <EditDemo demo={demo} onClose={() => setEditing(null)} />
              ) : (
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="min-w-0">
                    <p className="text-sm text-text">
                      {demoName(demo)} · {formatDate(demo.playedAtUtc)}
                    </p>
                    <p className="truncate text-xs text-text-muted">
                      {demo.source} · rundy do nauki: {demo.roundsCount}
                    </p>
                  </div>
                  <div className="flex gap-2">
                    <Button
                      variant="secondary"
                      size="sm"
                      aria-label={`Popraw: ${demoName(demo)}, ${formatDate(demo.playedAtUtc)}`}
                      onClick={() => setEditing(demo.id)}
                    >
                      Popraw
                    </Button>
                    <Button
                      variant="secondary"
                      size="sm"
                      aria-label={`Usuń: ${demoName(demo)}, ${formatDate(demo.playedAtUtc)}`}
                      onClick={() => {
                        remove.reset()
                        setDeleting(demo)
                      }}
                    >
                      Usuń
                    </Button>
                  </div>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
      {hasMore && (
        <Button variant="secondary" onClick={showMore}>
          Pokaż więcej
        </Button>
      )}

      {deleting && (
        <ConfirmDialog
          title="Usunąć demkę?"
          message={
            <>
              {demoName(deleting)}, {formatDate(deleting.playedAtUtc)}. Wytrenowane wersje modelu zostają.
              {remove.isError && <span className="block text-danger-400">{remove.error.message}</span>}
            </>
          }
          confirmLabel="Usuń"
          isConfirming={remove.isPending}
          onConfirm={() => remove.mutate(deleting.id, { onSuccess: () => setDeleting(null) })}
          onCancel={() => setDeleting(null)}
        />
      )}
    </Card>
  )
}
