import { Suspense } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import { PageSkeleton } from '../components/ui/Skeleton'
import { RouteErrorBoundary } from './RouteErrorBoundary'

/** The current page, with a skeleton while its code loads and a retry if that fails. */
export function PageOutlet() {
  const { pathname } = useLocation()

  return (
    <RouteErrorBoundary key={pathname}>
      <Suspense fallback={<PageSkeleton />}>
        <Outlet />
      </Suspense>
    </RouteErrorBoundary>
  )
}
