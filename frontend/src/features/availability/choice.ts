import type { ChoiceValue } from '../../components/ui/StatusChoice'
import type { DayAvailabilityStatus, DayStatus } from '../../services/availabilityApi'

/** The one-tap answer matching a declared day, or null when nothing is declared. */
export function choiceOf(status: DayStatus | undefined): ChoiceValue | null {
  if (status === 'Available') return 'Available'
  if (status === 'PartiallyAvailable') return 'Maybe'
  if (status === 'Off') return 'Unavailable'
  return null
}

/** The day status saved for a one-tap answer. */
export const statusOfChoice: Record<ChoiceValue, DayAvailabilityStatus> = {
  Available: 'Available',
  Maybe: 'PartiallyAvailable',
  Unavailable: 'Off',
}
