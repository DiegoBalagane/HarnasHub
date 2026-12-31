import { Button } from '../../../components/ui/Button'
import type { DayAnswer } from '../hours'
import { HoursPicker } from './HoursPicker'

/** One answer for several days at once: hours, "Cały dzień" or "Niedostępny". */
export function BulkAnswer({
  onAnswer,
  disabled,
}: {
  onAnswer: (answer: DayAnswer) => void
  disabled?: boolean
}) {
  return (
    <div className="flex min-w-0 flex-col gap-2">
      <p className="text-sm font-medium">Dostępny</p>
      <HoursPicker saved={null} showStatus={false} disabled={disabled} onSave={onAnswer} />
      <Button
        variant="secondary"
        disabled={disabled}
        className="border-danger-400! whitespace-nowrap text-danger-300!"
        onClick={() => onAnswer('off')}
      >
        Niedostępny
      </Button>
    </div>
  )
}
