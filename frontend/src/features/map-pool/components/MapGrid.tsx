import { mapNames } from '../../nades/labels'
import type { MapName } from '../../../services/nadesApi'

interface MapGridProps {
  /** Currently chosen map, if any. */
  value?: MapName
  onSelect: (map: MapName | undefined) => void
  /** Offers an "all maps" tile for places where no map is a valid choice. */
  allowAll?: boolean
  /** Sentence shown above the tiles. */
  hint?: string
}

const tileClass = (active: boolean) =>
  `relative flex h-20 items-end overflow-hidden rounded-xl border-2 bg-surface-raised p-2 text-left font-medium ${
    active ? 'border-primary-500' : 'border-transparent hover:border-control-border'
  }`

/** Clickable radar tiles for picking a map. */
export function MapGrid({ value, onSelect, allowAll, hint }: MapGridProps) {
  return (
    <div className="flex w-full flex-col gap-3">
      {hint && <p className="text-sm text-text-muted">{hint}</p>}
      <ul className="grid grid-cols-2 gap-2 sm:grid-cols-4">
        {allowAll && (
          <li className="col-span-full">
            <button
              type="button"
              aria-pressed={value === undefined}
              onClick={() => onSelect(undefined)}
              className={`${tileClass(value === undefined)} h-11 w-full items-center`}
            >
              Wszystkie mapy
            </button>
          </li>
        )}
        {mapNames.map((map) => (
          <li key={map}>
            <button
              type="button"
              aria-pressed={value === map}
              onClick={() => onSelect(map)}
              className={`${tileClass(value === map)} w-full`}
            >
              <img
                src={`/maps/${map.toLowerCase()}.webp`}
                alt=""
                loading="lazy"
                className="absolute inset-0 h-full w-full object-cover opacity-30"
              />
              <span className="relative">{map}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  )
}
