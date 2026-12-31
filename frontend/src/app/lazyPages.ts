import { lazy, type ComponentType } from 'react'

/** Splits a page into its own chunk; the page stays a named export of its module. */
function lazyPage<Name extends string>(load: () => Promise<Record<Name, ComponentType>>, name: Name) {
  return lazy(() => load().then((module) => ({ default: module[name] })))
}

/** Every signed-in page, loaded when first opened. */
export const Pages = {
  Admin: lazyPage(() => import('./routes/AdminPage'), 'AdminPage'),
  Attendance: lazyPage(() => import('./routes/AttendancePage'), 'AttendancePage'),
  Calendar: lazyPage(() => import('./routes/CalendarPage'), 'CalendarPage'),
  Dashboard: lazyPage(() => import('./routes/DashboardPage'), 'DashboardPage'),
  MatchDetail: lazyPage(() => import('./routes/MatchDetailPage'), 'MatchDetailPage'),
  MatchSheet: lazyPage(() => import('./routes/MatchSheetPage'), 'MatchSheetPage'),
  NotFound: lazyPage(() => import('./routes/NotFoundPage'), 'NotFoundPage'),
  OpponentProfile: lazyPage(() => import('./routes/OpponentProfilePage'), 'OpponentProfilePage'),
  OpponentReport: lazyPage(() => import('./routes/OpponentReportPage'), 'OpponentReportPage'),
  Opponents: lazyPage(() => import('./routes/OpponentsPage'), 'OpponentsPage'),
  Playbook: lazyPage(() => import('./routes/PlaybookPage'), 'PlaybookPage'),
  Recordings: lazyPage(() => import('./routes/RecordingsPage'), 'RecordingsPage'),
  Results: lazyPage(() => import('./routes/ResultsPage'), 'ResultsPage'),
  Roster: lazyPage(() => import('./routes/RosterPage'), 'RosterPage'),
  Settings: lazyPage(() => import('./routes/SettingsPage'), 'SettingsPage'),
  Stats: lazyPage(() => import('./routes/StatsPage'), 'StatsPage'),
  Tasks: lazyPage(() => import('./routes/TasksPage'), 'TasksPage'),
  TeamInfo: lazyPage(() => import('./routes/TeamInfoPage'), 'TeamInfoPage'),
}
