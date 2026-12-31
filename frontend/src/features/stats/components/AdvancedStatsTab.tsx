import { Link, useSearchParams } from 'react-router-dom'
import { Select } from '../../../components/ui/Input'
import { AddDemoEmptyState } from './AddDemoEmptyState'
import { mapNames } from '../../nades/labels'
import { matchCategories, matchCategoryLabels } from '../../results/labels'
import { lastOptions } from '../advancedStats'
import { useAdvancedStats } from '../hooks/useAdvancedStats'
import { AdvancedStatsTable } from './AdvancedStatsTable'
import { MapRatingHeatmap } from './MapRatingHeatmap'
import { PlayerFormChart } from './PlayerFormChart'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

/** "Zaawansowane" tab of the Rozwoj page: filters, per-player metrics table, per-map rating heatmap and form chart,
 * all computed from the stored match timelines (demos). */
export function AdvancedStatsTab() {
  const [searchParams, setSearchParams] = useSearchParams()
  const category = matchCategories.find((value) => value === searchParams.get('category')) ?? 'all'
  const map = mapNames.find((name) => name === searchParams.get('map')) ?? 'all'
  const last = lastOptions.find((option) => String(option.value) === searchParams.get('last'))?.value ?? 'all'

  function setFilter(key: 'category' | 'map' | 'last', value: string) {
    const next = new URLSearchParams(searchParams)
    if (value === 'all') next.delete(key)
    else next.set(key, value)
    setSearchParams(next, { replace: true })
  }
  const { data, isLoading, isError } = useAdvancedStats(
    category === 'all' ? undefined : category,
    map === 'all' ? undefined : map,
    last === 'all' ? undefined : Number(last),
  )

  return (
    <section className="flex w-full flex-col gap-6">
      <div className="grid gap-2 sm:grid-cols-3">
        <Select
          aria-label="Kategoria"
          value={category}
          onChange={(e) => setFilter('category', e.target.value)}
        >
          <option value="all">Wszystkie kategorie</option>
          {matchCategories.map((value) => (
            <option key={value} value={value}>
              {matchCategoryLabels[value]}
            </option>
          ))}
        </Select>
        <Select aria-label="Mapa" value={map} onChange={(e) => setFilter('map', e.target.value)}>
          <option value="all">Wszystkie mapy</option>
          {mapNames.map((name) => (
            <option key={name} value={name}>
              {name}
            </option>
          ))}
        </Select>
        <Select aria-label="Liczba meczów" value={last} onChange={(e) => setFilter('last', e.target.value)}>
          {lastOptions.map((option) => (
            <option key={option.label} value={option.value ?? 'all'}>
              {option.label}
            </option>
          ))}
        </Select>
      </div>

      {isLoading && <SectionLoading label="Ładowanie statystyk z demek…" />}
      {isError && <SectionError message="Nie udało się pobrać zaawansowanych statystyk." />}

      {data && data.players.length === 0 && data.matchesAnalyzed > 0 && (
        <p className="text-text-muted">
          Przeanalizowano {data.matchesAnalyzed} mecz(e) z demką, ale nikogo z widocznego składu nie
          rozpoznano po koncie Steam — poproś graczy o połączenie konta Steam w{' '}
          <Link to="/settings" className="text-primary-400 hover:underline">
            ustawieniach
          </Link>
          .
        </p>
      )}

      {data && data.players.length === 0 && data.matchesAnalyzed === 0 && (
        <AddDemoEmptyState
          title="Brak meczów z demką w tym filtrze."
          description="Zmień filtry. Nowe mecze pojawią się po dodaniu demki do wyniku."
        />
      )}

      {data && data.players.length > 0 && (
        <>
          <p className="text-sm text-text-muted">
            Na podstawie {data.matchesAnalyzed} {data.matchesAnalyzed === 1 ? 'meczu' : 'meczów'} z demką
            {data.matchesSkipped > 0 && ` (pominięto ${data.matchesSkipped} z nieczytelną osią czasu)`}.
          </p>
          <div className="flex flex-col gap-2">
            <h2 className="font-medium">Statystyki zaawansowane</h2>
            <AdvancedStatsTable players={data.players} />
          </div>
          <div className="flex flex-col gap-2">
            <h2 className="font-medium">Ocena HarnasHub na mapach</h2>
            <MapRatingHeatmap players={data.players} cells={data.mapCells} />
          </div>
          <div className="flex flex-col gap-2">
            <h2 className="font-medium">Forma w kolejnych meczach</h2>
            <PlayerFormChart players={data.players} form={data.form} />
          </div>
        </>
      )}
    </section>
  )
}
