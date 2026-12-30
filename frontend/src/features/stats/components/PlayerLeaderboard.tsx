import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { RATING_HINT } from '../../../constants'
import { Select } from '../../../components/ui/Input'
import { AddDemoEmptyState } from './AddDemoEmptyState'
import { StatLegend } from './StatLegend'
import type { PlayerLeaderboardEntry } from '../../../services/statsApi'
import { matchCategories, matchCategoryLabels } from '../../results/labels'
import { usePlayerLeaderboard } from '../hooks/useStats'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { Icon } from '../../../components/ui/Icon'

type SortKey =
  | 'matchesPlayed'
  | 'avgKills'
  | 'avgDeaths'
  | 'avgAssists'
  | 'avgAdr'
  | 'avgHeadshotPercentage'
  | 'avgKastPercentage'
  | 'avgEntryKills'
  | 'avgEntryDeaths'
  | 'avgUtilityDamage'
  | 'avgFlashAssists'
  | 'avgRating'

const columns: { key: SortKey; label: string; title: string }[] = [
  { key: 'avgRating', label: 'Ocena HarnasHub', title: `Średnia. ${RATING_HINT}` },
  { key: 'matchesPlayed', label: 'Mecze', title: 'Liczba rozegranych meczów w tym filtrze' },
  { key: 'avgKills', label: 'K', title: 'Średnie zabójstwa na mecz' },
  { key: 'avgDeaths', label: 'D', title: 'Średnie śmierci na mecz' },
  { key: 'avgAssists', label: 'A', title: 'Średnie asysty na mecz' },
  { key: 'avgAdr', label: 'ADR', title: 'Średnie obrażenia na rundę' },
  { key: 'avgHeadshotPercentage', label: 'HS%', title: 'Średni procent zabójstw w głowę' },
  { key: 'avgKastPercentage', label: 'KAST%', title: 'Średni KAST% (tylko mecze z importu demki)' },
  {
    key: 'avgEntryKills',
    label: 'EntryK',
    title: 'Średnie entry kille na mecz — pierwsze zabójstwo rundy (tylko mecze z importu demki)',
  },
  {
    key: 'avgEntryDeaths',
    label: 'EntryD',
    title: 'Średnie entry śmierci na mecz — pierwsza śmierć rundy (tylko mecze z importu demki)',
  },
  {
    key: 'avgUtilityDamage',
    label: 'UtilDmg',
    title: 'Średnie obrażenia granatami/ogniem na mecz (tylko mecze z importu demki)',
  },
  {
    key: 'avgFlashAssists',
    label: 'FlashA',
    title: 'Średnie asysty za oślepienie na mecz (tylko mecze z importu demki)',
  },
]

/** One match has no average to speak of, so its counts are shown whole. */
function countLabel(value: number, matchesPlayed: number): string {
  return value.toFixed(matchesPlayed === 1 ? 0 : 1)
}

function sortValue(entry: PlayerLeaderboardEntry, key: SortKey): number {
  return entry[key] ?? -1
}

/** Team-wide leaderboard: every player's stats averaged across their matches, sortable by column and filterable
 * by match category, so teammates can compare performance against each other. */
export function PlayerLeaderboard() {
  const [searchParams, setSearchParams] = useSearchParams()
  const category = matchCategories.find((value) => value === searchParams.get('category')) ?? 'all'
  const [sortKey, setSortKey] = useState<SortKey>('avgRating')
  const [sortDesc, setSortDesc] = useState(true)
  const {
    data: entries,
    isLoading,
    isError,
  } = usePlayerLeaderboard(category === 'all' ? undefined : category)

  const sorted = useMemo(() => {
    if (!entries) return []
    const copy = [...entries]
    copy.sort((a, b) => (sortValue(a, sortKey) - sortValue(b, sortKey)) * (sortDesc ? -1 : 1))
    return copy
  }, [entries, sortKey, sortDesc])

  function handleSort(key: SortKey) {
    if (key === sortKey) {
      setSortDesc((current) => !current)
    } else {
      setSortKey(key)
      setSortDesc(true)
    }
  }

  return (
    <section className="flex w-full flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="font-medium">Ranking zawodników</h2>
        <Select
          aria-label="Kategoria meczów"
          value={category}
          onChange={(event) => {
            const next = new URLSearchParams(searchParams)
            if (event.target.value === 'all') next.delete('category')
            else next.set('category', event.target.value)
            setSearchParams(next, { replace: true })
          }}
          className="!w-auto"
        >
          <option value="all">Wszystkie mecze</option>
          {matchCategories.map((value) => (
            <option key={value} value={value}>
              {matchCategoryLabels[value]}
            </option>
          ))}
        </Select>
      </div>

      {isLoading && <SectionLoading label="Ładowanie rankingu…" />}
      {isError && <SectionError message="Nie udało się pobrać rankingu." />}

      {entries?.length === 0 && (
        <AddDemoEmptyState
          title="Brak statystyk."
          description="Ranking policzy się sam po dodaniu demki do wyniku meczu."
        />
      )}

      {sorted.length > 0 && (
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="text-text-subtle">
              <tr>
                <th className="sticky left-0 z-10 bg-surface-page pb-2 pr-3 font-normal">Gracz</th>
                {columns.map((column) => (
                  <th
                    key={column.key}
                    title={column.title}
                    onClick={() => handleSort(column.key)}
                    tabIndex={0}
                    onKeyDown={(event) => {
                      if (event.key !== 'Enter' && event.key !== ' ') return
                      event.preventDefault()
                      handleSort(column.key)
                    }}
                    aria-sort={sortKey === column.key ? (sortDesc ? 'descending' : 'ascending') : 'none'}
                    className={`h-11 cursor-pointer select-none pr-3 font-normal hover:text-text-muted ${
                      sortKey === column.key ? 'text-text' : ''
                    }`}
                  >
                    {column.label}
                    {sortKey === column.key && (
                      <Icon name={sortDesc ? 'arrowDown' : 'arrowUp'} className="ml-1 inline h-3.5 w-3.5" />
                    )}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {sorted.map((entry) => (
                <tr key={entry.userId} className="border-t border-surface-card text-text-muted">
                  <td className="sticky left-0 z-10 bg-surface-page py-2 pr-3 font-medium whitespace-nowrap">
                    <span
                      className="block max-w-28 truncate sm:max-w-56"
                      title={entry.inGameNickname ?? entry.displayName}
                    >
                      {entry.inGameNickname ?? entry.displayName}
                    </span>
                  </td>
                  <td className="pr-3 font-medium text-text">{entry.avgRating.toFixed(2)}</td>
                  <td className="pr-3">{entry.matchesPlayed}</td>
                  <td className="pr-3">{countLabel(entry.avgKills, entry.matchesPlayed)}</td>
                  <td className="pr-3">{countLabel(entry.avgDeaths, entry.matchesPlayed)}</td>
                  <td className="pr-3">{countLabel(entry.avgAssists, entry.matchesPlayed)}</td>
                  <td className="pr-3">{entry.avgAdr.toFixed(1)}</td>
                  <td className="pr-3">{entry.avgHeadshotPercentage.toFixed(0)}%</td>
                  <td className="pr-3">
                    {entry.avgKastPercentage !== null ? `${entry.avgKastPercentage.toFixed(0)}%` : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgEntryKills !== null
                      ? countLabel(entry.avgEntryKills, entry.matchesPlayed)
                      : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgEntryDeaths !== null
                      ? countLabel(entry.avgEntryDeaths, entry.matchesPlayed)
                      : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgUtilityDamage !== null ? entry.avgUtilityDamage.toFixed(0) : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgFlashAssists !== null
                      ? countLabel(entry.avgFlashAssists, entry.matchesPlayed)
                      : '—'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {sorted.length > 0 && <StatLegend items={columns} />}
    </section>
  )
}
