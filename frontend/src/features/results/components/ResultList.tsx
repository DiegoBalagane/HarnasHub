import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { AsyncContent } from '../../../components/ui/AsyncContent'
import { Button } from '../../../components/ui/Button'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Select } from '../../../components/ui/Input'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { mapNames } from '../../nades/labels'
import { RESULTS_PAGE_SIZE } from '../constants'
import { filterFromParams, filterResults, groupResults } from '../groupResults'
import { useResults } from '../hooks/useResults'
import { matchCategories, matchCategoryLabels } from '../labels'
import { ResultRow } from './ResultRow'

/** Logged results grouped by tournament or league, filtered by map and category (kept in the URL). */
export function ResultList() {
  const results = useResults()
  const canManage = useIsCoachOrManager()
  const [params, setParams] = useSearchParams()
  const [limit, setLimit] = useState(RESULTS_PAGE_SIZE)
  const filter = useMemo(() => filterFromParams(params), [params])
  const matching = useMemo(() => filterResults(results.data ?? [], filter), [results.data, filter])
  const groups = useMemo(() => groupResults(matching.slice(0, limit)), [matching, limit])

  function setFilter(key: 'map' | 'category', value: string) {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
    setLimit(RESULTS_PAGE_SIZE)
  }

  return (
    <AsyncContent
      isLoading={results.isPending}
      isError={results.isLoadingError}
      errorMessage="Nie udało się pobrać wyników."
      onRetry={() => void results.refetch()}
    >
      {() =>
        results.data?.length === 0 ? (
          <EmptyState
            icon="results"
            title="Brak zapisanych wyników."
            description={
              canManage
                ? 'Dodaj pierwszy przyciskiem „+ Dodaj wynik”. Statystyki graczy pojawią się po zaimportowaniu demki.'
                : 'Trener doda je tutaj.'
            }
          />
        ) : (
          <div className="flex w-full min-w-0 flex-col gap-5">
            <div className="grid grid-cols-2 gap-2 sm:max-w-md">
              <Select aria-label="Mapa" value={filter.map} onChange={(e) => setFilter('map', e.target.value)}>
                <option value="">Każda mapa</option>
                {mapNames.map((map) => (
                  <option key={map} value={map}>
                    {map}
                  </option>
                ))}
              </Select>
              <Select
                aria-label="Rodzaj meczu"
                value={filter.category}
                onChange={(e) => setFilter('category', e.target.value)}
              >
                <option value="">Każdy typ</option>
                {matchCategories.map((category) => (
                  <option key={category} value={category}>
                    {matchCategoryLabels[category]}
                  </option>
                ))}
              </Select>
            </div>

            {matching.length === 0 && <EmptyState title="Żaden mecz nie pasuje do filtrów." />}

            {groups.map((group) => (
              <section key={group.key} className="flex min-w-0 flex-col gap-2">
                <h2 className="text-sm font-semibold break-words text-text-muted">{group.label}</h2>
                <ul className="flex flex-col gap-2">
                  {group.results.map((result) => (
                    <ResultRow key={result.id} result={result} canManage={canManage} />
                  ))}
                </ul>
              </section>
            ))}

            {matching.length > limit && (
              <Button variant="secondary" onClick={() => setLimit(limit + RESULTS_PAGE_SIZE)}>
                Pokaż więcej
              </Button>
            )}
          </div>
        )
      }
    </AsyncContent>
  )
}
