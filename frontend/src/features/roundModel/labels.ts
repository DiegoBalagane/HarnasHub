import type { ModelEvaluation, ModelVersion } from '../../services/modelApi'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

/** Match or training date as shown in the panel. */
export const formatDate = (iso: string) => dateFormatter.format(new Date(iso))

/** "Better than the simple table: yes/no" from the test's own condition. */
export function beatsTable(evaluation: ModelEvaluation): 'tak' | 'nie' | 'nie sprawdzono' {
  const status = evaluation.criteria.find((c) => c.check === 'BeatsBaseline')?.status
  return status === 'Passed' ? 'tak' : status === 'Failed' ? 'nie' : 'nie sprawdzono'
}

/** What happens when the model says about 70%, from the measured band closest to it; null without test rounds. */
export function calibrationSentence(evaluation: ModelEvaluation): string | null {
  const measured = evaluation.calibration.filter((bin) => bin.rounds > 0)
  if (measured.length === 0) return null

  const distance = (value: number) => Math.abs(value - 0.7)
  const bin = measured.reduce((best, next) =>
    distance(next.meanPredicted) < distance(best.meanPredicted) ? next : best,
  )
  const percent = (value: number) => Math.round(value * 100)
  return `Gdy model mówi ${percent(bin.meanPredicted)}%, strona wygrywa rundę w ${percent(bin.observed)}% przypadków.`
}

/** The one status badge of a version. */
export function versionStatus(version: ModelVersion) {
  if (version.isActive) return { tone: 'success', text: 'Włączona' } as const
  if (!version.compatible || version.learnedFromOwnMatches)
    return { tone: 'neutral', text: 'Wymaga nowego treningu' } as const
  if (version.passed) return { tone: 'info', text: 'Można włączyć' } as const
  return { tone: 'warning', text: 'Nie spełnia warunków' } as const
}
