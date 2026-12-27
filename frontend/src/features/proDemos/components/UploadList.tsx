import { memo } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import type { ProDemoJob } from '../../../services/proDemosApi'
import { useDismissJob } from '../hooks/useProDemos'

const statusText = (job: ProDemoJob) => {
  if (job.status === 'Queued') return 'w kolejce'
  if (job.status === 'Running') return `analiza ${job.progress}%`
  if (job.status === 'Failed') return 'błąd'
  return job.warning ? 'dodana z ostrzeżeniem' : 'duplikat'
}

/** Uploads the server is still working on, and those that added nothing or need a look, with the reason. */
export const UploadList = memo(function UploadList({ jobs }: { jobs: ProDemoJob[] }) {
  const dismiss = useDismissJob()
  if (jobs.length === 0) return null

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">W toku i do sprawdzenia (ostatnie 7 dni)</h2>
      <ul className="flex max-h-80 flex-col gap-1 overflow-y-auto text-sm">
        {jobs.map((job) => {
          const name = job.fileName ?? 'demka bez nazwy'
          const reason = job.error ?? job.duplicateReason ?? job.warning
          const finished = job.status === 'Failed' || job.status === 'Succeeded'
          return (
            <li key={job.jobId} className="flex flex-wrap items-center justify-between gap-2 py-1">
              <div className="min-w-0">
                <p className="truncate text-text">
                  {name} · {statusText(job)}
                </p>
                {reason && (
                  <p className={job.error ? 'text-xs text-danger-400' : 'text-xs text-warning-300'}>
                    {reason}
                  </p>
                )}
              </div>
              {finished && (
                <Button
                  variant="secondary"
                  size="sm"
                  aria-label={`Usuń z listy: ${name}`}
                  onClick={() => dismiss.mutate(job.jobId)}
                >
                  Usuń z listy
                </Button>
              )}
            </li>
          )
        })}
      </ul>
      {dismiss.isError && (
        <p role="alert" className="text-sm text-danger-400">
          {dismiss.error.message}
        </p>
      )}
    </Card>
  )
})
