import { useEffect, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { modelApi, type TrainingDemos } from '../../../services/modelApi'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useJob } from '../../jobs/hooks/useJob'
import { useCancelTraining, useInvalidateModel } from '../hooks/useRoundModel'

interface TrainingResult {
  number: number
  passed: boolean
  skippedMatches: number
}

interface TrainingPanelProps {
  data: TrainingDemos
  runningJobId: string | null
  matchesSinceLastTraining: number | null
}

/** The training button, progress and cancelling; what is still missing is said by the readiness card. */
export function TrainingPanel({ data, runningJobId, matchesSinceLastTraining }: TrainingPanelProps) {
  const [startedJobId, setStartedJobId] = useState<string | null>(null)
  const invalidate = useInvalidateModel()
  const start = useMutation({
    mutationFn: modelApi.train,
    onSuccess: ({ jobId }) => {
      setStartedJobId(jobId)
      invalidate()
    },
  })
  const cancel = useCancelTraining()
  // Keeps following a training found on the server after it ends, so its outcome stays on screen.
  if (runningJobId && runningJobId !== startedJobId) setStartedJobId(runningJobId)
  const training = useJob<TrainingResult>(runningJobId ?? startedJobId)

  useEffect(() => {
    if (training.isSucceeded || training.isFailed) invalidate()
  }, [training.isSucceeded, training.isFailed, invalidate])

  const busy = start.isPending || training.isActive

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Trening</h2>
      {!data.canTrain && (
        <p className="text-sm text-warning-300">
          Trening jest zablokowany, dopóki nie ma co najmniej {data.minimumMatches} meczów i{' '}
          {data.minimumRounds} rund.
        </p>
      )}
      {data.canTrain && matchesSinceLastTraining === 0 && (
        <p className="text-sm text-warning-300">
          Od ostatniego treningu nie doszły nowe demki pro — wynik się nie zmieni.
        </p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button
          onClick={() => start.mutate()}
          disabled={!data.canTrain || !data.storageConfigured || busy}
          isLoading={start.isPending}
        >
          Trenuj model
        </Button>
        {training.isActive && (
          <Button variant="secondary" onClick={() => cancel.mutate()} isLoading={cancel.isPending}>
            Anuluj trening
          </Button>
        )}
      </div>
      {training.isActive && <JobProgress job={training.job} isStarting={!training.job} />}
      {(start.isError || cancel.isError || training.error) && (
        <p role="alert" className="text-sm text-danger-400">
          {start.error?.message ?? cancel.error?.message ?? training.error}
        </p>
      )}
      {training.result && (
        <p role="status" className="text-sm text-text">
          Powstała wersja {training.result.number}.{' '}
          {training.result.passed ? 'Można ją włączyć.' : 'Nie spełnia warunków włączenia — powody niżej.'}
          {training.result.skippedMatches > 0 &&
            ` Pominięto nieczytelne mecze: ${training.result.skippedMatches}.`}
        </p>
      )}
    </Card>
  )
}
