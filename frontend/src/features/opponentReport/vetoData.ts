import type { OpponentReport } from '../../services/opponentReportApi'
import type { OpponentMatch } from '../../services/opponentsApi'
import type { VetoSuggestion } from '../../services/vetoApi'

/** Whether FACEIT gave us anything about them; without it no advantage or FACEIT recommendation is shown. */
export function hasOpponentData(report: OpponentReport): boolean {
  return report.theirTeamGames + report.theirSoloGames > 0
}

/** Whether the veto assistant knows anything about this opponent: FACEIT data, their recorded vetoes or a match of ours
 * against them with its map logged. */
export function hasVetoData(
  report: OpponentReport,
  suggestion: Pick<VetoSuggestion, 'recordedOpponentVetoes'> | undefined,
  matches: Pick<OpponentMatch, 'mapName'>[],
): boolean {
  return (
    hasOpponentData(report) ||
    (suggestion?.recordedOpponentVetoes ?? 0) > 0 ||
    matches.some((match) => !!match.mapName)
  )
}
