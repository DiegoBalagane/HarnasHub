import { memo, useMemo, useState } from 'react'
import type { AdvancedPlayer } from '../../../services/advancedStatsApi'
import { advancedColumns, sortPlayers } from '../advancedStats'
import { Icon } from '../../../components/ui/Icon'
import { StatLegend } from './StatLegend'

interface AdvancedStatsTableProps {
  players: AdvancedPlayer[]
}

/** Sortable table of the per-player advanced metrics; every header carries a Polish tooltip explaining the metric. */
function AdvancedStatsTableInner({ players }: AdvancedStatsTableProps) {
  const [sortKey, setSortKey] = useState('rating')
  const [desc, setDesc] = useState(true)

  const sorted = useMemo(() => {
    const column = advancedColumns.find((c) => c.key === sortKey) ?? advancedColumns[0]
    return sortPlayers(players, column, desc)
  }, [players, sortKey, desc])

  function handleSort(key: string) {
    if (key === sortKey) {
      setDesc((current) => !current)
    } else {
      setSortKey(key)
      setDesc(true)
    }
  }

  return (
    <>
      <div className="overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead className="text-text-subtle">
            <tr>
              <th className="sticky left-0 z-10 bg-surface-page pb-2 pr-3 font-normal">Gracz</th>
              {advancedColumns.map((column) => (
                <th
                  key={column.key}
                  title={column.title}
                  aria-sort={sortKey === column.key ? (desc ? 'descending' : 'ascending') : 'none'}
                  onClick={() => handleSort(column.key)}
                  tabIndex={0}
                  onKeyDown={(event) => {
                    if (event.key !== 'Enter' && event.key !== ' ') return
                    event.preventDefault()
                    handleSort(column.key)
                  }}
                  className={`h-11 cursor-pointer select-none pr-3 font-normal hover:text-text-muted ${
                    column.key === 'rating' ? '' : 'whitespace-nowrap'
                  } ${sortKey === column.key ? 'text-text' : ''}`}
                >
                  {column.label}
                  {sortKey === column.key && (
                    <Icon name={desc ? 'arrowDown' : 'arrowUp'} className="ml-1 inline h-3.5 w-3.5" />
                  )}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {sorted.map((player) => (
              <tr key={player.userId} className="border-t border-surface-card text-text-muted">
                <td className="sticky left-0 z-10 bg-surface-page py-2 pr-3 font-medium whitespace-nowrap">
                  <span className="block max-w-28 truncate sm:max-w-56" title={player.name}>
                    {player.name}
                  </span>
                </td>
                {advancedColumns.map((column) => (
                  <td key={column.key} className="whitespace-nowrap pr-3">
                    {column.format(player)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <StatLegend items={advancedColumns} />
    </>
  )
}

export const AdvancedStatsTable = memo(AdvancedStatsTableInner)
