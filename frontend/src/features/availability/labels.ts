import type { DayStatus } from '../../services/availabilityApi'

/** There are two answers, "Dostępny" (all day or in hours) and "Niedostępny". */
export const dayStatusLabels: Record<DayStatus, string> = {
  Available: 'Dostępny',
  PartiallyAvailable: 'Dostępny',
  Off: 'Niedostępny',
  NotSet: 'Brak odpowiedzi',
}

export const fullDayLabel = 'Cały dzień'

/** Badge classes per status; vacation days use `vacationColor` instead. */
export const dayStatusColors: Record<DayStatus, string> = {
  Available: 'border-success-700 bg-success-950 text-success-300',
  PartiallyAvailable: 'border-warning-700 bg-warning-950 text-warning-300',
  Off: 'border-surface-border bg-surface-card text-text-subtle',
  NotSet: 'border-surface-border bg-surface-page text-text-subtle',
}

export const vacationColor = 'border-status-vacation bg-status-vacation/15 text-status-vacation'
export const vacationLabel = 'Urlop'

export const weekdayLabels = ['Pon', 'Wt', 'Śr', 'Czw', 'Pt', 'Sob', 'Nd']
