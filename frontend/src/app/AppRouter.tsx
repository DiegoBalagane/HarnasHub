import { Navigate, Route, Routes, useLocation } from 'react-router-dom'
import type { ComponentType } from 'react'
import { AuthLayout } from './AuthLayout'
import { Layout } from './Layout'
import { Pages } from './lazyPages'
import { ProtectedRoute } from './ProtectedRoute'
import { AuthCallbackPage } from './routes/AuthCallbackPage'
import { LoginPage } from './routes/LoginPage'
import { SteamCallbackPage } from './routes/SteamCallbackPage'

/** Old route → Playbook tab, so bookmarks and deep links (?map=, ?tactic=, ?board=) keep working. */
const legacyPlaybookRoutes: Record<string, string> = {
  '/map-strategy': 'overview',
  '/nades': 'nades',
  '/tactics': 'tactics',
  '/analysis-boards': 'boards',
  '/materials': 'materials',
  '/maps': 'pool',
}

/** Every authenticated page, keyed by path. */
const protectedRoutes: [string, ComponentType][] = [
  ['/dashboard', Pages.Dashboard],
  ['/calendar', Pages.Calendar],
  ['/match-sheet', Pages.MatchSheet],
  ['/tasks', Pages.Tasks],
  ['/results', Pages.Results],
  ['/results/:id', Pages.MatchDetail],
  ['/recordings', Pages.Recordings],
  ['/playbook', Pages.Playbook],
  ['/stats', Pages.Stats],
  ['/opponents', Pages.Opponents],
  ['/opponents/profile', Pages.OpponentProfile],
  ['/opponents/report', Pages.OpponentReport],
  ['/roster', Pages.Roster],
  ['/attendance', Pages.Attendance],
  ['/info', Pages.TeamInfo],
  ['/settings', Pages.Settings],
  ['/admin', Pages.Admin],
]

/** Redirects a retired route to its new home, carrying the original query string over. */
function LegacyRedirect({ to, tab }: { to: string; tab?: string }) {
  const { search } = useLocation()
  const params = new URLSearchParams(search)
  if (tab) params.set('tab', tab)
  const query = params.toString()
  return <Navigate to={query ? `${to}?${query}` : to} replace />
}

/** All routes. Pages that must not remount when the session changes live outside {@link Layout}. */
export function AppRouter() {
  return (
    <Routes>
      <Route element={<AuthLayout />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/auth/callback" element={<AuthCallbackPage />} />
        <Route path="/settings/steam" element={<SteamCallbackPage />} />
      </Route>
      <Route element={<Layout />}>
        <Route path="/" element={<Navigate to="/dashboard" replace />} />
        {protectedRoutes.map(([path, Page]) => (
          <Route
            key={path}
            path={path}
            element={
              <ProtectedRoute>
                <Page />
              </ProtectedRoute>
            }
          />
        ))}
        <Route path="/events" element={<LegacyRedirect to="/calendar" />} />
        {Object.entries(legacyPlaybookRoutes).map(([path, tab]) => (
          <Route key={path} path={path} element={<LegacyRedirect to="/playbook" tab={tab} />} />
        ))}
        <Route path="*" element={<Pages.NotFound />} />
      </Route>
    </Routes>
  )
}
