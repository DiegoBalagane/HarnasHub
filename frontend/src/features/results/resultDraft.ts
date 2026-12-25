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

/** Names of the fields still needed before a result can be saved. */
export function missingDraftFields(draft: ResultDraft): string[] {
  return [
    draft.opponent === '' && 'przeciwnik',
    draft.ourScore === '' && 'nasz wynik',
    draft.opponentScore === '' && 'wynik przeciwnika',
    draft.category === 'Tournament' && draft.tournamentId === '' && 'turniej',
    draft.category === 'League' && draft.leagueId === '' && 'liga',
  ].filter((name): name is string => name !== false)
}

/** True when the draft has everything a result needs before it can be saved. */
export function isDraftComplete(draft: ResultDraft): boolean {
  return missingDraftFields(draft).length === 0
}
