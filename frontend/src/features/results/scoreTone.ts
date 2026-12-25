/** Text colour for a score: win green, loss red, draw neutral (a 12:12 must not read as a loss). */
export function scoreToneClass(ourScore: number, opponentScore: number): string {
  if (ourScore > opponentScore) return 'text-success-400'
  if (ourScore < opponentScore) return 'text-danger-400'
  return 'text-text-muted'
}

/** The outcome in words, so a result never depends on colour alone. */
export function scoreOutcomeLabel(ourScore: number, opponentScore: number): string {
  if (ourScore > opponentScore) return 'Wygrana'
  if (ourScore < opponentScore) return 'Przegrana'
  return 'Remis'
}
