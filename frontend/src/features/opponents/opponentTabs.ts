/** Tabs of one opponent's page; "profile" is our own history, the rest is the report about them. */
export const opponentTabs = [
  { id: 'profile', label: 'Profil' },
  { id: 'summary', label: 'Najważniejsze' },
  { id: 'maps', label: 'Mapy i veto' },
  { id: 'players', label: 'Gracze' },
  { id: 'demos', label: 'Demki' },
] as const

export type OpponentTab = (typeof opponentTabs)[number]['id']

/** The tab named in the URL, or the route's default for a missing or unknown one. */
export function opponentTabFrom(value: string | null, fallback: OpponentTab): OpponentTab {
  return opponentTabs.find((tab) => tab.id === value)?.id ?? fallback
}
