import { useEffect, useState } from 'react'
import { UI_TIMINGS } from '../../constants'

/** `hidden` = loading just started (show nothing), `skeleton`, `slow` = skeleton plus a note, `done`. */
export type LoadingPhase = 'hidden' | 'skeleton' | 'slow' | 'done'

/** Times a loading state: nothing for 150 ms, then a skeleton that stays at least 300 ms, a note after 8 s. */
export function useLoadingPhase(isLoading: boolean): LoadingPhase {
  const [phase, setPhase] = useState<LoadingPhase>(isLoading ? 'hidden' : 'done')
  const [shownAt, setShownAt] = useState(0)

  if (isLoading && phase === 'done') setPhase('hidden')
  if (!isLoading && phase === 'hidden') setPhase('done')

  useEffect(() => {
    if (isLoading) {
      const show = setTimeout(() => {
        setShownAt(Date.now())
        setPhase('skeleton')
      }, UI_TIMINGS.skeletonDelayMs)
      const slow = setTimeout(() => setPhase('slow'), UI_TIMINGS.slowNoticeMs)
      return () => {
        clearTimeout(show)
        clearTimeout(slow)
      }
    }

    const remaining = Math.max(0, UI_TIMINGS.skeletonMinMs - (Date.now() - shownAt))
    const hide = setTimeout(() => setPhase('done'), remaining)
    return () => clearTimeout(hide)
  }, [isLoading, shownAt])

  return phase
}
