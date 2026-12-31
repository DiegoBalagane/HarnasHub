import type { NavIconName } from './NavIcon'

/** A single navigation link; `to` doubles as the route prefix used for active-state matching. */
export interface NavItem {
  to: string
  label: string
  icon: NavIconName
}

/** A block of sidebar links, separated from the previous one by a line (and titled when `label` is set). */
export interface NavSection {
  label?: string
  items: NavItem[]
  /** When true the whole section is shown to Managers only. */
  managerOnly?: boolean
}

const items = {
  today: { to: '/dashboard', label: 'Dzisiaj', icon: 'dashboard' },
  calendar: { to: '/calendar', label: 'Kalendarz', icon: 'calendar' },
  tasks: { to: '/tasks', label: 'Zadania', icon: 'tasks' },
  results: { to: '/results', label: 'Mecze', icon: 'results' },
  opponents: { to: '/opponents', label: 'Rywale', icon: 'opponents' },
  stats: { to: '/stats', label: 'Rozwój', icon: 'stats' },
  playbook: { to: '/playbook', label: 'Playbook', icon: 'playbook' },
  roster: { to: '/roster', label: 'Skład', icon: 'roster' },
  attendance: { to: '/attendance', label: 'Frekwencja', icon: 'attendance' },
  info: { to: '/info', label: 'Serwery i linki', icon: 'info' },
  admin: { to: '/admin', label: 'Panel admina', icon: 'admin' },
} satisfies Record<string, NavItem>

/** All sidebar sections in display order. */
export const navSections: NavSection[] = [
  { items: [items.today, items.calendar, items.tasks] },
  { items: [items.results, items.opponents, items.stats] },
  { items: [items.playbook] },
  { items: [items.roster, items.attendance, items.info] },
  { label: 'Administracja', managerOnly: true, items: [items.admin] },
]

/** The four links of the phone bottom bar (the fifth slot is "Więcej"): players get tasks, coaches matches. */
export function bottomNavItems(isCoachOrManager: boolean): NavItem[] {
  return [items.today, items.calendar, isCoachOrManager ? items.results : items.tasks, items.playbook]
}

/** True when the current path is the item's route or one nested under it (e.g. /results/:id for /results). */
export function isNavItemActive(item: NavItem, pathname: string): boolean {
  return pathname === item.to || pathname.startsWith(`${item.to}/`)
}

/** Title of the current page for the phone top bar. */
export function pageTitle(pathname: string): string {
  if (pathname === '/settings') return 'Ustawienia'
  if (pathname === '/recordings') return 'Nagrania rozmów'
  return (
    navSections.flatMap((section) => section.items).find((item) => isNavItemActive(item, pathname))?.label ??
    'HarnasHub'
  )
}
