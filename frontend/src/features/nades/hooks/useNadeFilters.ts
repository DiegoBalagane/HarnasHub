import { useCallback, useMemo } from 'react'
import { useSearchParams } from 'react-router-dom'
import type { GrenadeType } from '../../../services/nadesApi'
import type { NadeFilters, SideFilter } from '../filterNades'
import { grenadeTypes } from '../labels'

/** Query parameters owned by the grenade tab. */
export const nadeFilterParams = ['side', 'type', 'q', 'view'] as const

/** Radar or list presentation of the grenade tab. */
export type NadeView = 'list' | 'map'

const sideFilters: SideFilter[] = ['CT', 'T', 'none']

/** Grenade filters and view kept in the URL, so they survive a reload and "back"; unknown values are ignored. */
export function useNadeFilters() {
  const [searchParams, setSearchParams] = useSearchParams()
  const sideParam = searchParams.get('side')
  const typeParam = searchParams.get('type') ?? ''
  const query = searchParams.get('q') ?? ''
  const view: NadeView = searchParams.get('view') === 'map' ? 'map' : 'list'

  const filters = useMemo<NadeFilters>(() => {
    const chosen = typeParam.split(',')
    return {
      side: sideFilters.find((side) => side === sideParam) ?? null,
      types: grenadeTypes.filter((type) => chosen.includes(type)),
      query,
    }
  }, [sideParam, typeParam, query])

  const update = useCallback(
    (changes: Partial<Record<(typeof nadeFilterParams)[number], string | null>>) => {
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)
          for (const [key, value] of Object.entries(changes)) {
            if (value) next.set(key, value)
            else next.delete(key)
          }
          return next
        },
        { replace: true },
      )
    },
    [setSearchParams],
  )

  const toggleType = useCallback(
    (type: GrenadeType) => {
      const next = filters.types.includes(type)
        ? filters.types.filter((chosen) => chosen !== type)
        : grenadeTypes.filter((candidate) => candidate === type || filters.types.includes(candidate))
      update({ type: next.join(',') })
    },
    [filters.types, update],
  )

  return {
    filters,
    view,
    isFiltered: filters.side !== null || filters.types.length > 0 || query !== '',
    setSide: useCallback((side: SideFilter | null) => update({ side }), [update]),
    setQuery: useCallback((q: string) => update({ q }), [update]),
    setView: useCallback((next: NadeView) => update({ view: next === 'map' ? next : null }), [update]),
    toggleType,
    clear: useCallback(() => update({ side: null, type: null, q: null }), [update]),
  }
}
