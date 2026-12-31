import type { ChoiceValue } from '../../components/ui/StatusChoice'
import type { DayStatus } from '../../services/availabilityApi'

/** The one-tap answer matching a declared day, or null when nothing is declared. */
export function choiceOf(status: DayStatus | undefined): ChoiceValue | null {
  if (status === 'Available' || status === 'PartiallyAvailable') return 'Available'
  if (status === 'Off') return 'Unavailable'
  return null
}
