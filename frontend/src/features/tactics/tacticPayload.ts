import type { TacticDetail, UpdateTacticPayload } from '../../services/tacticsApi'

/** The save payload that keeps a tactic exactly as it was read; change only what was edited. A save replaces the whole
 * tactic, so anything left out would be deleted. */
export function toUpdatePayload(tactic: TacticDetail): UpdateTacticPayload {
  const { name, economy, note, players, steps } = tactic
  return { name, economy, note, players, steps }
}
