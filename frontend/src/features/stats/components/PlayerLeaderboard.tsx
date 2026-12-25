import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import type { MatchCategory } from '../../../services/resultsApi'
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
  { key: 'avgRating', label: 'Rating', title: 'Średni rating' },
]

function sortValue(entry: PlayerLeaderboardEntry, key: SortKey): number {
  return entry[key] ?? -1
}

/** Team-wide leaderboard: every player's stats averaged across their matches, sortable by column and filterable
 * by match category, so teammates can compare performance against each other. */
export function PlayerLeaderboard() {
  const [category, setCategory] = useState<MatchCategory | 'all'>('all')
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
      <div className="flex items-center justify-between">
        <h2 className="font-medium">Ranking zawodników</h2>
        <select
          value={category}
          onChange={(event) => setCategory(event.target.value as MatchCategory | 'all')}
          className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        >
          <option value="all">Wszystkie mecze</option>
          {matchCategories.map((value) => (
            <option key={value} value={value}>
              {matchCategoryLabels[value]}
            </option>
          ))}
        </select>
      </div>

      {isLoading && <SectionLoading label="Ładowanie…" />}
      {isError && <SectionError message="Nie udało się pobrać rankingu." />}

      {entries?.length === 0 && (
        <p className="text-text-muted">
          Brak statystyk — zaimportuj demkę przy wyniku w{' '}
          <Link to="/results" className="text-primary-400 hover:underline">
            Wynikach
          </Link>
          .
        </p>
      )}

      {sorted.length > 0 && (
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="text-text-subtle">
              <tr>
                <th className="pb-2 pr-3 font-normal">Gracz</th>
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
                    className={`cursor-pointer select-none pb-2 pr-3 font-normal hover:text-text-muted ${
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
                  <td className="py-1.5 pr-3 font-medium">{entry.inGameNickname ?? entry.displayName}</td>
                  <td className="pr-3">{entry.matchesPlayed}</td>
                  <td className="pr-3">{entry.avgKills.toFixed(1)}</td>
                  <td className="pr-3">{entry.avgDeaths.toFixed(1)}</td>
                  <td className="pr-3">{entry.avgAssists.toFixed(1)}</td>
                  <td className="pr-3">{entry.avgAdr.toFixed(1)}</td>
                  <td className="pr-3">{entry.avgHeadshotPercentage.toFixed(0)}%</td>
                  <td className="pr-3">
                    {entry.avgKastPercentage !== null ? `${entry.avgKastPercentage.toFixed(0)}%` : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgEntryKills !== null ? entry.avgEntryKills.toFixed(1) : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgEntryDeaths !== null ? entry.avgEntryDeaths.toFixed(1) : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgUtilityDamage !== null ? entry.avgUtilityDamage.toFixed(0) : '—'}
                  </td>
                  <td className="pr-3">
                    {entry.avgFlashAssists !== null ? entry.avgFlashAssists.toFixed(1) : '—'}
                  </td>
                  <td className="pr-3 font-medium text-text">{entry.avgRating.toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
