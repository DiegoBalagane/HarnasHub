import { useCallback, useMemo } from 'react'
import { useSearchParams } from 'react-router-dom'
import { viewFromParams, viewToParams, type MatchTab, type MatchView } from '../matchUrl'

/** The match page's tab, round and player, kept in the URL: a tab change adds history, a filter change replaces it. */
export function useMatchView() {
  const [params, setParams] = useSearchParams()
  const view = useMemo(() => viewFromParams(params), [params])

  const update = useCallback(
    (patch: Partial<MatchView>, replace: boolean) =>
      setParams((current) => viewToParams({ ...viewFromParams(current), ...patch }), { replace }),
    [setParams],
  )

  const setTab = useCallback((tab: MatchTab) => update({ tab }, false), [update])
  const setRound = useCallback((round: number | null) => update({ tab: 'rounds', round }, true), [update])
  const openRound = useCallback((round: number) => update({ tab: 'rounds', round }, false), [update])
  const setPlayer = useCallback((player: string) => update({ player }, true), [update])

  return { ...view, setTab, setRound, openRound, setPlayer }
}
