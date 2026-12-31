import { memo } from 'react'
import { Card } from '../../../components/ui/Card'
import type { ModelReadiness, ReadinessStage } from '../../../services/modelApi'

type StepState = 'done' | 'current' | 'todo'

const marks: Record<StepState, { icon: string; label: string; className: string }> = {
  done: { icon: '✓', label: 'zrobione', className: 'text-success-400' },
  current: { icon: '→', label: 'teraz', className: 'text-primary-400' },
  todo: { icon: '○', label: 'później', className: 'text-text-muted' },
}

// The step each stage is working on, counted from 0.
const currentStep: Record<ReadinessStage, number> = {
  StorageMissing: 0,
  CollectingData: 0,
  ReadyToTrain: 1,
  Training: 1,
  GateFailed: 2,
  ReadyToActivate: 3,
  Active: 4,
  ActiveIncompatible: 1,
}

/** The path from demos to key moments: where the team is and the one thing to do next. */
export const ReadinessCard = memo(function ReadinessCard({ data }: { data: ModelReadiness }) {
  const current = currentStep[data.stage]
  const steps = [
    {
      title: 'Demki',
      detail: (
        <>
          <p>
            Mecze: {data.matches.have} z {data.matches.need} · rundy: {data.rounds.have} z {data.rounds.need}{' '}
            · serie: {data.series} (z demek pro). Nasze mecze do sprawdzenia: {data.ownMatches}.
          </p>
          {data.ownMatchesUnusable.map(({ count, reason }) => (
            <p key={reason} className="text-warning-300">
              Nasze mecze pominięte: {count} — {reason}.
            </p>
          ))}
        </>
      ),
    },
    { title: 'Trening', detail: null },
    {
      title: 'Warunki włączenia',
      detail: data.failedChecks.length > 0 && (
        <ul className="flex flex-col gap-1">
          {data.failedChecks.map(({ check, reason, advice }) => (
            <li key={check}>
              {reason} <span className="text-text">{advice}</span>
            </li>
          ))}
        </ul>
      ),
    },
    { title: 'Włączenie', detail: null },
    {
      title: 'Kluczowe momenty',
      detail: (
        <p>
          Zadziałają dla naszych meczów: {data.ownMatchesReadyForKeyMoments}. Zawodnicy zobaczą je dopiero,
          gdy trener je udostępni.
        </p>
      ),
    },
  ]

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Co dalej</h2>
      <p role="status" className="text-sm font-medium text-text">
        {data.nextStep}
      </p>
      <ol className="flex flex-col gap-2 text-sm">
        {steps.map((step, index) => {
          const state: StepState = index < current ? 'done' : index === current ? 'current' : 'todo'
          const mark = marks[state]
          return (
            <li
              key={step.title}
              className="flex gap-2"
              aria-current={state === 'current' ? 'step' : undefined}
            >
              <span aria-hidden="true" className={`w-4 shrink-0 ${mark.className}`}>
                {mark.icon}
              </span>
              <div className="min-w-0 text-text-muted">
                <p className={state === 'todo' ? 'text-text-muted' : 'text-text'}>
                  {index + 1}. {step.title}
                  <span className="sr-only"> — {mark.label}</span>
                </p>
                {step.detail}
              </div>
            </li>
          )
        })}
      </ol>
    </Card>
  )
})
