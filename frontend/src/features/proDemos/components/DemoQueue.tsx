import { memo } from 'react'
import { Button } from '../../../components/ui/Button'
import {
  isPending,
  useProUploadStore,
  type ProUploadItem,
  type UploadStatus,
} from '../stores/useProUploadStore'

const statusLabels: Record<UploadStatus, string> = {
  queued: 'w kolejce',
  uploading: 'wgrywanie',
  analysing: 'analiza',
  done: 'gotowa',
  duplicate: 'duplikat',
  error: 'błąd',
}

const tones: Partial<Record<UploadStatus, string>> = {
  done: 'text-success-400',
  duplicate: 'text-warning-300',
  error: 'text-danger-400',
}

const QueueRow = memo(function QueueRow({ item }: { item: ProUploadItem }) {
  const retry = useProUploadStore((state) => state.retry)
  const inProgress = item.status === 'uploading' || item.status === 'analysing'
  const percent = Math.round(item.progress * 100)

  return (
    <li className="flex flex-col gap-1 rounded-lg bg-surface-raised px-3 py-1.5">
      <div className="flex justify-between gap-3">
        <span className="min-w-0 truncate">{item.file.name}</span>
        <span className={`shrink-0 ${tones[item.status] ?? 'text-text-muted'}`}>
          {statusLabels[item.status]}
          {inProgress && ` ${percent}%`}
        </span>
      </div>
      {inProgress && (
        <div
          role="progressbar"
          aria-label={`${statusLabels[item.status]}: ${item.file.name}`}
          aria-valuemin={0}
          aria-valuemax={100}
          aria-valuenow={percent}
          className="h-1 rounded bg-surface-card"
        >
          <div className="h-1 rounded bg-primary-500" style={{ width: `${percent}%` }} />
        </div>
      )}
      {item.message && (
        <span className={`text-xs ${tones[item.status] ?? 'text-text-muted'}`}>{item.message}</span>
      )}
      {item.status === 'error' && (
        <Button
          size="sm"
          variant="secondary"
          className="self-start"
          aria-label={`Spróbuj ponownie: ${item.file.name}`}
          onClick={() => retry(item.id)}
        >
          Spróbuj ponownie
        </Button>
      )}
    </li>
  )
})

/** The files being sent and analysed, with what happened to each. */
export function DemoQueue() {
  const items = useProUploadStore((state) => state.items)
  const clearFinished = useProUploadStore((state) => state.clearFinished)
  if (items.length === 0) return null

  const pending = items.filter(isPending).length
  return (
    <div className="flex flex-col gap-2">
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm text-text-muted">
        <span role="status">
          {pending > 0
            ? `Zostało ${pending} z ${items.length}. Nie zamykaj tej karty — przerwane pliki trzeba wgrać ponownie.`
            : `Zakończono ${items.length} z ${items.length}.`}
        </span>
        {pending < items.length && (
          <Button variant="secondary" size="sm" onClick={clearFinished}>
            Wyczyść zakończone
          </Button>
        )}
      </div>
      <ul className="flex max-h-80 flex-col gap-1 overflow-y-auto text-sm">
        {items.map((item) => (
          <QueueRow key={item.id} item={item} />
        ))}
      </ul>
    </div>
  )
}
