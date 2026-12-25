import type { MapName } from '../../services/nadesApi'
import type { MatchCategory } from '../../services/resultsApi'

/** The editable fields shared by the "add" and "edit" result forms, as the inputs hold them. */
export interface ResultDraft {
  opponent: string
  ourScore: string
  opponentScore: string
  mapName: MapName | ''
  /** Local `yyyy-MM-ddTHH:mm`, '' when not chosen. */
  playedAt: string
  category: MatchCategory
  tournamentId: string
  leagueId: string
}

export const emptyResultDraft: ResultDraft = {
  opponent: '',
  ourScore: '',
  opponentScore: '',
  mapName: '',
  playedAt: '',
  category: 'Scrimmage',
  tournamentId: '',
  leagueId: '',
}

/** True when the draft has everything a result needs before it can be saved. */
export function isDraftComplete(draft: ResultDraft): boolean {
  return (
    draft.opponent !== '' &&
    draft.ourScore !== '' &&
    draft.opponentScore !== '' &&
    (draft.category !== 'Tournament' || draft.tournamentId !== '') &&
    (draft.category !== 'League' || draft.leagueId !== '')
  )
}
