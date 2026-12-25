import { useEffect, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { UI_TIMINGS } from '../../constants'
import { Button } from './Button'
import { ErrorState } from './ErrorState'
import { ListSkeleton, Skeleton } from './Skeleton'

/** Asks again for whatever the current screen shows. */
function useRetryActive() {
  const queryClient = useQueryClient()
  return () => void queryClient.refetchQueries({ type: 'active' })
}

/** Loading placeholder of one section: nothing for 150 ms, then a skeleton, after 8 s a note with a retry. */
export function SectionLoading({ label, compact = false }: { label: string; compact?: boolean }) {
  const [phase, setPhase] = useState<'hidden' | 'skeleton' | 'slow'>('hidden')
  const retry = useRetryActive()

  useEffect(() => {
    const show = setTimeout(() => setPhase('skeleton'), UI_TIMINGS.skeletonDelayMs)
    const slow = setTimeout(() => setPhase('slow'), UI_TIMINGS.slowNoticeMs)
    return () => {
      clearTimeout(show)
      clearTimeout(slow)
    }
  }, [])

  return (
    <div aria-busy="true" className="flex w-full flex-col gap-2">
      <span className="sr-only">{label}</span>
      {phase !== 'hidden' && (compact ? <Skeleton className="h-6 w-full max-w-xs" /> : <ListSkeleton />)}
      {phase === 'slow' && (
        <div role="status" className="flex flex-wrap items-center gap-3 text-sm text-text-muted">
          To trwa dłużej niż zwykle.
          <Button variant="secondary" size="sm" onClick={retry}>
            Spróbuj ponownie
          </Button>
        </div>
      )}
    </div>
  )
}

/** Failed section with a retry; `compact` fits inside a panel. */
export function SectionError({ message, compact = false }: { message: string; compact?: boolean }) {
  const retry = useRetryActive()

  if (!compact) return <ErrorState message={message} onRetry={retry} />

  return (
    <div role="alert" className="flex flex-wrap items-center gap-2 text-sm text-danger-400">
      <span>{message}</span>
      <Button variant="secondary" size="sm" onClick={retry}>
        Spróbuj ponownie
      </Button>
    </div>
  )
}
