/** Tabs of the match page. */
export const matchTabIds = ['overview', 'rounds', 'players', 'ai', 'voice'] as const

export type MatchTab = (typeof matchTabIds)[number]

/** What the match page keeps in its URL, so a round or a player can be linked. */
export interface MatchView {
  tab: MatchTab
  round: number | null
  player: string
}

/** Reads the view from URL parameters; a round without a tab opens the rounds tab. */
export function viewFromParams(params: URLSearchParams): MatchView {
  const round = Number(params.get('round'))
  const tab = params.get('tab') as MatchTab | null
  const validRound = Number.isInteger(round) && round > 0 ? round : null
  return {
    tab: tab && matchTabIds.includes(tab) ? tab : validRound ? 'rounds' : 'overview',
    round: validRound,
    player: params.get('player') ?? '',
  }
}

/** Writes a view back to URL parameters, leaving out defaults. */
export function viewToParams({ tab, round, player }: MatchView): URLSearchParams {
  const params = new URLSearchParams()
  if (tab !== 'overview') params.set('tab', tab)
  if (round !== null && tab === 'rounds') params.set('round', String(round))
  if (player && tab === 'players') params.set('player', player)
  return params
}
