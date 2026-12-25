import type { ReactNode } from 'react'
import { Button } from './Button'
import { ErrorState } from './ErrorState'
import { ListSkeleton } from './Skeleton'
import { useLoadingPhase } from './useLoadingPhase'

interface AsyncContentProps {
  /** `isPending` of a query: true only while there is no data yet, so background refetches keep the content. */
  isLoading: boolean
  /** True when there is nothing to show because the request failed (`isLoadingError`). */
  isError?: boolean
  errorMessage?: string
  onRetry?: () => void
  /** Placeholder shaped like the content. */
  skeleton?: ReactNode
  /** Called only once data is there. */
  children: () => ReactNode
}

/** Loading, slow-loading, failure and content of one section, following the app's loading rules. */
export function AsyncContent({
  isLoading,
  isError,
  errorMessage,
  onRetry,
  skeleton,
  children,
}: AsyncContentProps) {
  const phase = useLoadingPhase(isLoading)

  if (isError) return <ErrorState message={errorMessage} onRetry={onRetry} />
  if (phase === 'done') return children()
  if (phase === 'hidden') return null

  return (
    <div aria-busy="true" className="flex flex-col gap-3">
      <span className="sr-only">Ładowanie…</span>
      {skeleton ?? <ListSkeleton />}
      {phase === 'slow' && (
        <div
          role="status"
          className="flex flex-wrap items-center justify-center gap-3 text-sm text-text-muted"
        >
          To trwa dłużej niż zwykle.
          {onRetry && (
            <Button variant="secondary" size="sm" onClick={onRetry}>
              Spróbuj ponownie
            </Button>
          )}
        </div>
      )}
    </div>
  )
}
