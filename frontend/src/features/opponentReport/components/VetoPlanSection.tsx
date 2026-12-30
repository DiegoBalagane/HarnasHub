import { memo } from 'react'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { VetoFormat, VetoPlan } from '../../../services/opponentReportApi'
import { vetoActionClasses, vetoActionLabels, vetoActorLabels } from '../../veto/labels'

/** Props of {@link VetoPlanSection}. */
interface VetoPlanSectionProps {
  plans: VetoPlan[]
  format: VetoFormat
  onFormatChange: (format: VetoFormat) => void
}

const formats: VetoFormat[] = ['Bo1', 'Bo3']

/** Simulated veto step by step (assuming we start), with the reason behind every move. */
export const VetoPlanSection = memo(function VetoPlanSection({
  plans,
  format,
  onFormatChange,
}: VetoPlanSectionProps) {
  const plan = plans.find((candidate) => candidate.format === format)

  return (
    <section className="flex flex-col gap-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-lg font-medium">Rekomendowane veto (z FACEIT)</h2>
        <SegmentedControl
          label="Format meczu"
          options={formats.map((option) => ({ id: option, label: option.toUpperCase() }))}
          value={format}
          onChange={onFormatChange}
        />
      </div>
      <p className="text-xs text-text-subtle">
        FACEIT nie podaje kolejności banów — ruchy rywala są przewidywane z tego, co grają. Zakładamy, że
        zaczynamy.
      </p>
      {plan && (
        <ol className="flex flex-col gap-1">
          {plan.steps.map((step) => (
            <li
              key={step.order}
              className="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-1 rounded-xl bg-surface-card px-3 py-2 text-sm"
            >
              <span className="w-5 text-text-subtle tabular-nums">{step.order}.</span>
              <span className="w-24 text-text-muted">{vetoActorLabels[step.actor]}</span>
              <span
                className={`h-fit rounded-full border px-2 py-0.5 text-xs ${vetoActionClasses[step.action]}`}
              >
                {vetoActionLabels[step.action]}
              </span>
              <span className="w-20 font-medium">{step.mapName}</span>
              <span className="w-full min-w-0 text-xs break-words text-text-muted">{step.reason}</span>
            </li>
          ))}
        </ol>
      )}
    </section>
  )
})
