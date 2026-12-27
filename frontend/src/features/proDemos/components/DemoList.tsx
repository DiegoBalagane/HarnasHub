import { useState, type FormEvent } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { Pager } from '../../../components/ui/Pager'
import { PRO_DEMO_PAGE_SIZE } from '../../../constants'
import type { TrainingDemo } from '../../../services/modelApi'
import { formatDate } from '../../roundModel/labels'
import { useDeleteDemo, useUpdateDemo } from '../hooks/useProDemos'
import { dateToUtc, demoName } from '../labels'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

/** Inline form correcting one demo's date and source. */
function EditDemo({ demo, onClose }: { demo: TrainingDemo; onClose: () => void }) {
  const update = useUpdateDemo()
  const [day, setDay] = useState(demo.playedAtUtc.slice(0, 10))
  const [source, setSource] = useState(demo.source)
  useUnsavedWork(day !== demo.playedAtUtc.slice(0, 10) || source !== demo.source)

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

/** The analysed demos, with date/source correction and removal. */
export function DemoList({ demos }: { demos: TrainingDemo[] }) {
  const remove = useDeleteDemo()
  const [editing, setEditing] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<TrainingDemo | null>(null)
  const [requestedPage, setPage] = useState(0)
  const pageCount = Math.max(1, Math.ceil(demos.length / PRO_DEMO_PAGE_SIZE))
  // Removing demos can leave the requested page past the end.
  const page = Math.min(requestedPage, pageCount - 1)
  const visible = demos.slice(page * PRO_DEMO_PAGE_SIZE, (page + 1) * PRO_DEMO_PAGE_SIZE)

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Demki pro w bazie: {demos.length}</h2>

      {demos.length === 0 ? (
        <EmptyState
          title="Nie ma jeszcze żadnej demki."
          description="Wgraj demki pro powyżej. Lista pokazuje tylko te, których analiza się udała."
        />
      ) : (
        <ul className="flex flex-col divide-y divide-surface-raised">
          {visible.map((demo) => (
            <li key={demo.id} className="py-1">
              {editing === demo.id ? (
                <EditDemo demo={demo} onClose={() => setEditing(null)} />
              ) : (
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="min-w-0">
                    <p className="text-sm text-text">
                      {demoName(demo)} · {formatDate(demo.playedAtUtc)}
                    </p>
                    {demo.fileName && <p className="text-xs break-all text-text">{demo.fileName}</p>}
                    <p className="text-xs text-text-muted">wgrana {formatDate(demo.createdAtUtc)}</p>
                    <p className="truncate text-xs text-text-muted">
                      {demo.source} · rundy do nauki: {demo.roundsCount}
                    </p>
                    {!demo.hasBenchmarks && (
                      <p className="text-xs text-warning-300">
                        Bez wartości odniesienia — usuń i wgraj ponownie, jeśli mapa jest w puli.
                      </p>
                    )}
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
      {pageCount > 1 && (
        // Paging away would drop the open correction form.
        <Pager
          label="Strony listy demek"
          page={page}
          pageCount={pageCount}
          disabled={editing !== null}
          onChange={setPage}
        />
      )}

      {deleting && (
        <ConfirmDialog
          title="Usunąć demkę?"
          message={
            <>
              {demoName(deleting)}, {formatDate(deleting.playedAtUtc)}. Wartości odniesienia przeliczą się bez
              niej; wytrenowane wersje modelu zostają.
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
